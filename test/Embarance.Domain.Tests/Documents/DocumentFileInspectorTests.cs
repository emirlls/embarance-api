using System;
using System.Linq;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Documents;

public class DocumentFileInspectorTests
{
    private static readonly byte[] Pdf = [.. "%PDF-1.7\n"u8.ToArray(), 1, 2, 3];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
    private static readonly byte[] Exe = [0x4D, 0x5A, 0x90, 0x00, 0x03];

    private readonly DocumentFileInspector _inspector = new();

    [Theory]
    [InlineData("tutanak.pdf", DocumentFileType.Pdf, "application/pdf")]
    [InlineData("TUTANAK.PDF", DocumentFileType.Pdf, "application/pdf")]
    public void Accepts_pdf(string fileName, DocumentFileType type, string contentType)
    {
        var file = _inspector.Inspect(fileName, Pdf);

        file.FileType.ShouldBe(type);
        file.ContentType.ShouldBe(contentType);
        file.SizeInBytes.ShouldBe(Pdf.Length);
    }

    [Theory]
    [InlineData("hasar.jpg")]
    [InlineData("hasar.jpeg")]
    public void Accepts_jpeg(string fileName)
    {
        _inspector.Inspect(fileName, Jpeg).FileType.ShouldBe(DocumentFileType.Jpeg);
    }

    [Fact]
    public void Accepts_png()
    {
        _inspector.Inspect("ruhsat.png", Png).ContentType.ShouldBe("image/png");
    }

    [Theory]
    [InlineData("tutanak.pdf", "png")]
    [InlineData("tutanak.pdf", "exe")]
    [InlineData("foto.png", "jpeg")]
    [InlineData("arsiv.zip", "pdf")]
    [InlineData("noextension", "pdf")]
    public void Rejects_content_that_does_not_match_an_accepted_extension(string fileName, string content)
    {
        var bytes = content switch { "png" => Png, "exe" => Exe, "jpeg" => Jpeg, _ => Pdf };

        Should.Throw<BusinessException>(() => _inspector.Inspect(fileName, bytes))
            .Code.ShouldBe(ExceptionCodes.Document.UnsupportedFileType);
    }

    [Fact]
    public void Rejects_an_empty_file()
    {
        Should.Throw<BusinessException>(() => _inspector.Inspect("a.pdf", []))
            .Code.ShouldBe(ExceptionCodes.Document.EmptyFile);
    }

    [Fact]
    public void Rejects_a_file_over_the_size_limit()
    {
        var content = new byte[DocumentConstants.MaxFileSizeBytes + 1];
        Pdf.CopyTo(content, 0);

        var exception = Should.Throw<BusinessException>(() => _inspector.Inspect("a.pdf", content));
        exception.Code.ShouldBe(ExceptionCodes.Document.FileTooLarge);
        exception.Data[ExceptionDataKeys.MaxSizeInMegabytes].ShouldBe(DocumentConstants.MaxFileSizeInMegabytes);
    }

    [Fact]
    public void Keeps_only_the_file_name_without_any_path()
    {
        _inspector.Inspect("..\\..\\etc/evil.pdf", Pdf).FileName.ShouldBe("evil.pdf");
    }

    [Fact]
    public void Computes_the_sha256_of_the_content()
    {
        var file = _inspector.Inspect("a.pdf", Pdf);

        file.Sha256.Length.ShouldBe(DocumentConstants.Sha256Length);
        file.Sha256.ShouldAllBe(c => "0123456789abcdef".Contains(c));
    }
}
