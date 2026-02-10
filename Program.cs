using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

class Program
{
    private const int FSCTL_SET_SPARSE = 0x900C4;

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(
        SafeFileHandle hDevice,
        int dwIoControlCode,
        IntPtr lpInBuffer,
        int nInBufferSize,
        IntPtr lpOutBuffer,
        int nOutBufferSize,
        out int lpBytesReturned,
        IntPtr lpOverlapped);

    static async Task Main()
    {
        Console.WriteLine("Allocating 5 GB (real size), please wait a while...");
        await Allocate(5L * 1024 * 1024 * 1024);
        Console.WriteLine("Allocation of 5 real GB completed successfully.");

        Console.WriteLine("Pre-allocating 10 GB (so it's fake size), please wait a while...");
        Preallocate(10L * 1024 * 1024 * 1024);
        Console.WriteLine("Pre-allocation of 10 fake GB completed successfully.");

        Console.WriteLine("Press the ENTER key to exit from the program.");
        Console.ReadLine();
    }

    static void Preallocate(long size)
    {
        using var fs = new FileStream("pre_allocated.bin", FileMode.Create, FileAccess.Write, FileShare.None);

        DeviceIoControl(fs.SafeFileHandle, FSCTL_SET_SPARSE,
            IntPtr.Zero, 0, IntPtr.Zero, 0, out _, IntPtr.Zero);

        fs.SetLength(size);
    }

    static async Task Allocate(long size)
    {
        const int chunkSize = 16 * 1024 * 1024;

        byte[] buffer = new byte[chunkSize];

        using var fs = new FileStream(
            "allocated.bin",
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: chunkSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan
        );

        long written = 0;

        while (written < size)
        {
            int toWrite = (int)Math.Min(chunkSize, size - written);
            await fs.WriteAsync(buffer, 0, toWrite);
            written += toWrite;
        }

        await fs.FlushAsync();
        fs.Close();
        await fs.DisposeAsync();
    }
}
