using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>File uploads (Stage 6.5).</summary>
public class RuntimeFileUploaderTests
{
    private sealed class FakeFile(string name, long size, string contentType = "application/octet-stream") : IBrowserFile
    {
        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public long Size => size;
        public string ContentType => contentType;
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            if (size > maxAllowedSize) throw new IOException("too big");
            return new MemoryStream(new byte[size]);
        }
    }

    private sealed class FakeApi : IProductApiClient
    {
        public ProductApiResult<ProductApiUploadedFile> Result = new(ProductApiStatus.Ok, new("abc123", "id.pdf", "application/pdf", 10, "/api/product/files/abc123"));
        public readonly List<(HttpMethod Method, string Path, object? Body)> Sent = new();
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
        {
            Sent.Add((method, path, body));
            return Task.FromResult((ProductApiResult<TResponse>)(object)Result);
        }
    }

    private static HiggsField Field(string? rules = null) => new()
    {
        DisplayName = "ID proof", FieldName = "ID proof", EntityFieldName = "IdProofFileId", FieldType = HiggsFieldType.FileUpload, ValidationRulesJson = rules,
    };

    [Fact]
    public async Task A_chosen_file_is_sent_once_and_the_field_keeps_its_id()
    {
        var api = new FakeApi();
        var result = await new RuntimeFileUploader(api).UploadAsync(Field(), new FakeFile("Aadhaar.JPG", 1200));

        Assert.Equal("abc123", result.FileId);
        Assert.Null(result.Error);
        var (method, path, body) = Assert.Single(api.Sent);
        Assert.Equal(HttpMethod.Post, method);
        Assert.Equal("api/product/files", path);
        var upload = Assert.IsType<ProductApiUpload>(body);
        Assert.Equal(("Aadhaar.JPG", "image/jpeg", "IdProofFileId", 1200), (upload.FileName, upload.ContentType, upload.Field, upload.Content.Length));
    }

    [Theory]
    [InlineData("notes.txt", 100, null, "Choose a JPG, PNG or PDF file.")]
    [InlineData("big.pdf", 6 * 1024 * 1024, null, "Choose a file of 5 MB or less.")]
    [InlineData("scan.png", 100, """{"accept":".pdf"}""", "Choose a PDF file.")]
    [InlineData("scan.pdf", 3 * 1024 * 1024, """{"maxSizeMb":2}""", "Choose a file of 2 MB or less.")]
    [InlineData("scan.pdf", 3 * 1024 * 1024, """{"maxSizeMb":"20"}""", null)]          // never above the server's 5 MB, but 3 MB is fine
    [InlineData("empty.pdf", 0, null, "That file is empty.")]
    public async Task Files_the_field_or_server_wont_take_are_refused_before_sending(string name, long size, string? rules, string? error)
    {
        var api = new FakeApi();
        var result = await new RuntimeFileUploader(api).UploadAsync(Field(rules), new FakeFile(name, size));
        Assert.Equal(error, result.Error);
        Assert.Equal(error == null ? 1 : 0, api.Sent.Count);
    }

    [Theory]
    [InlineData(null, ".jpg,.jpeg,.png,.pdf", 5)]
    [InlineData("""{"accept":"jpg, png"}""", ".jpg,.jpeg,.png", 5)]
    [InlineData("""{"accept":".exe,.pdf","maxSizeMb":1.5}""", ".pdf", 1.5)]
    [InlineData("""{"accept":".exe"}""", ".jpg,.jpeg,.png,.pdf", 5)]                   // nothing the server takes: keep its list
    [InlineData("not json", ".jpg,.jpeg,.png,.pdf", 5)]
    public void Limits_from_the_field(string? rules, string accept, double mb)
    {
        var (extensions, maxBytes) = RuntimeFileUploader.Limits(Field(rules));
        Assert.Equal(accept, string.Join(",", extensions));
        Assert.Equal((long)(mb * 1024 * 1024), maxBytes);
    }

    [Theory]
    [InlineData(null, false, 1, null)]
    [InlineData("""{"multiple":true}""", true, 10, null)]
    [InlineData("""{"multiple":true,"maxFiles":4,"entity":"Apartments"}""", true, 4, "Apartments")]
    [InlineData("""{"multiple":false,"maxFiles":4}""", false, 1, null)]
    [InlineData("not json", false, 1, null)]
    public void A_field_can_keep_several_files_and_name_its_entity(string? rules, bool multiple, int max, string? entity)
    {
        var uploader = new RuntimeFileUploader(new FakeApi());
        Assert.Equal(multiple, uploader.AllowsMultiple(Field(rules)));
        Assert.Equal(max, uploader.MaxFiles(Field(rules)));
        Assert.Equal(entity, RuntimeFileUploader.EntityOf(Field(rules)));
    }

    [Fact]
    public async Task The_upload_names_the_entity_so_the_server_can_tell_apartment_photos_from_documents()
    {
        var api = new FakeApi();
        await new RuntimeFileUploader(api).UploadAsync(Field("""{"entity":"Apartments"}"""), new FakeFile("front.jpg", 100));
        var upload = Assert.IsType<ProductApiUpload>(Assert.Single(api.Sent).Body);
        Assert.Equal(("Apartments", "IdProofFileId"), (upload.Entity, upload.Field));
    }

    [Fact]
    public async Task The_servers_message_reaches_the_user()
    {
        var api = new FakeApi { Result = new(ProductApiStatus.Failed, null, 400, new ApiProblem("Bad Request", "The file content is not a valid .pdf file.", 400)) };
        var result = await new RuntimeFileUploader(api).UploadAsync(Field(), new FakeFile("fake.pdf", 10));
        Assert.Null(result.FileId);
        Assert.Equal("The file content is not a valid .pdf file.", result.Error);
    }
}
