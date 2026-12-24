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

        /// <summary>True when the field keeps several files (its ids joined with commas), e.g. the photos of an apartment.</summary>
        bool AllowsMultiple(HiggsField field) => false;

        /// <summary>The most files a multi-file field keeps.</summary>
        int MaxFiles(HiggsField field) => 1;
    }

    /// <summary>
    /// Opens an uploaded file for display (a thumbnail on a card). Register one in DI; with none, cards show no pictures.
    /// </summary>
    public interface IHiggsFileImages
    {
        /// <summary>A data: URL for the image with this file id, or null when it can't be shown (not found, not allowed, not an image).</summary>
        Task<string?> DataUrlAsync(string fileId, CancellationToken cancellationToken = default);
    }

    /// <summary>The stored file's id, or a message for the user.</summary>
    public sealed record HiggsUploadResult(string? FileId, string? Error)
    {
        public static HiggsUploadResult Failed(string error) => new(null, error);
    }
}
