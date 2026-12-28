using System.Text;

namespace PRLab.Application.Models.DB.Seeding;

public sealed record EntityExportDocument(string FileName, byte[] Content, string ContentType)
{
    public EntityExportDocument(string fileName, string json) : this(fileName, Encoding.UTF8.GetBytes(json), "application/json")
    {
    }
}
