using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Forms;

namespace Higgs.Blazor.Common
{
    /// <summary>
    /// Sends a chosen file to the app's server and returns the id the field keeps. Register one in DI and every file
    /// field uploads as soon as a file is chosen; with none registered, a file field keeps only the file's name.
    /// </summary>
    public interface IHiggsFileUploader
    {
        /// <summary>The file types a field accepts, for the file picker (e.g. ".jpg,.png,.pdf").</summary>
        string AcceptFor(HiggsField field);

        Task<HiggsUploadResult> UploadAsync(HiggsField field, IBrowserFile file, CancellationToken cancellationToken = default);
    }

    /// <summary>The stored file's id, or a message for the user.</summary>
    public sealed record HiggsUploadResult(string? FileId, string? Error)
    {
        public static HiggsUploadResult Failed(string error) => new(null, error);
    }
}
