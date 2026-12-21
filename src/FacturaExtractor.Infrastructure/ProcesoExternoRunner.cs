using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using FacturaExtractor.Application.Modelos.Opciones;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Infrastructure;

public class ProcesoExternoRunner
{
    private readonly FacturaExtractorOptions _opciones;

    public ProcesoExternoRunner(IOptions<FacturaExtractorOptions> opciones)
    {
        _opciones = opciones.Value;
    }

    public async Task<byte[]> Ejecutar(string ejecutable, IReadOnlyList<string> argumentos, byte[]? entrada = null)
    {
        var inicio = new ProcessStartInfo(ejecutable)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var argumento in argumentos)
        {
            inicio.ArgumentList.Add(argumento);
        }

        using var proceso = new Process { StartInfo = inicio };
        IniciarProceso(proceso, ejecutable);

        var timeout = TimeSpan.FromSeconds(_opciones.TimeoutProcesoSegundos);
        using var cancelacion = new CancellationTokenSource(timeout);

        // stdout y stderr se leen en paralelo con la escritura de stdin: si no, el proceso
        // se puede bloquear cuando se llena el buffer de alguno de los pipes.
        var lecturaSalida = LeerTodo(proceso.StandardOutput.BaseStream, cancelacion.Token);
        var lecturaErrores = proceso.StandardError.ReadToEndAsync(cancelacion.Token);
        var escrituraEntrada = EscribirEntrada(proceso, entrada, cancelacion.Token);

        byte[] salida;
        string errores;
        try
        {
            await escrituraEntrada;
            salida = await lecturaSalida;
            errores = await lecturaErrores;
            await proceso.WaitForExitAsync(cancelacion.Token);
        }
        catch (OperationCanceledException excepcion)
        {
            proceso.Kill(entireProcessTree: true);
            throw new ProcesoExternoException($"'{ejecutable}' superó el timeout de {_opciones.TimeoutProcesoSegundos} s", excepcion);
        }

        var terminoConError = proceso.ExitCode != 0;
        if (terminoConError)
        {
            var detalleErrores = errores.Trim();
            throw new ProcesoExternoException($"'{ejecutable}' terminó con código {proceso.ExitCode}: {detalleErrores}");
        }

        return salida;
    }

    public async Task<string> EjecutarYLeerTexto(string ejecutable, IReadOnlyList<string> argumentos, byte[]? entrada = null)
    {
        var salida = await Ejecutar(ejecutable, argumentos, entrada);
        var texto = Encoding.UTF8.GetString(salida);
        return texto;
    }

    private static void IniciarProceso(Process proceso, string ejecutable)
    {
        try
        {
            proceso.Start();
        }
        catch (Win32Exception excepcion)
        {
            throw new ProcesoExternoException($"No se pudo ejecutar '{ejecutable}': {excepcion.Message}", excepcion);
        }
    }

    private static async Task<byte[]> LeerTodo(Stream origen, CancellationToken cancelacion)
    {
        using var memoria = new MemoryStream();
        await origen.CopyToAsync(memoria, cancelacion);
        var bytes = memoria.ToArray();
        return bytes;
    }

    private static async Task EscribirEntrada(Process proceso, byte[]? entrada, CancellationToken cancelacion)
    {
        var stdin = proceso.StandardInput.BaseStream;
        try
        {
            if (entrada is not null)
            {
                await stdin.WriteAsync(entrada, cancelacion);
                await stdin.FlushAsync(cancelacion);
            }
        }
        catch (IOException)
        {
            // El proceso cerró stdin antes de tiempo (por ejemplo, porque falló):
            // el error real se informa con el exit code y stderr.
        }
        finally
        {
            stdin.Close();
        }
    }
}
