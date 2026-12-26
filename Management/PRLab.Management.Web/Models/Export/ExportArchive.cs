using System.IO.Compression;

namespace PRLab.Management.Web.Models.Export;

public static class ExportArchive
{
    public static async Task<byte[]> CreateAsync(IEnumerable<(string Name, byte[] Content)> files, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                await using var stream = archive.CreateEntry(file.Name).Open();
                await stream.WriteAsync(file.Content, ct);
            }
        }

        return buffer.ToArray();
    }
}
