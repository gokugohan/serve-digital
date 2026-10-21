using ServeDigital.Domain.Documents;

namespace ServeDigital.UnitTests.Domain;

public class DocumentTests
{
    private static readonly Guid TestUserId = Guid.NewGuid();
    private static readonly Guid TestCaseId = Guid.NewGuid();

    [Fact]
    public void Create_WithValidInputs_CreatesDocumentWithEmptyVersions()
    {
        var doc = Document.Create(
            "Passport Copy",
            DocumentType.Identification,
            TestUserId,
            TestCaseId,
            description: "Scanned copy of applicant passport");

        Assert.NotEqual(Guid.Empty, doc.Id);
        Assert.Equal("Passport Copy", doc.Title);
        Assert.Equal(DocumentType.Identification, doc.DocumentType);
        Assert.Equal(TestCaseId, doc.CaseId);
        Assert.Equal("Scanned copy of applicant passport", doc.Description);
        Assert.Equal(TestUserId, doc.CreatedByUserId);
        Assert.Empty(doc.Versions);
        Assert.Null(doc.LatestVersion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyTitle_ThrowsArgumentException(string? invalidTitle)
    {
        Assert.Throws<ArgumentException>(() =>
            Document.Create(invalidTitle!, DocumentType.SupportingDocument, TestUserId));
    }

    [Fact]
    public void Create_WithTitleExceeding200Chars_ThrowsArgumentException()
    {
        var longTitle = new string('D', 201);
        Assert.Throws<ArgumentException>(() =>
            Document.Create(longTitle, DocumentType.SupportingDocument, TestUserId));
    }

    [Fact]
    public void AddVersion_AppendsVersionWithIncrementingVersionNumber()
    {
        var doc = Document.Create("Articles of Association", DocumentType.ArticlesOfIncorporation, TestUserId);

        var v1 = doc.AddVersion(
            "articles_v1.pdf",
            "application/pdf",
            1024,
            "storage/doc_v1.bin",
            "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
            TestUserId);

        Assert.Equal(1, v1.VersionNumber);
        Assert.Single(doc.Versions);
        Assert.Equal(v1, doc.LatestVersion);

        var v2 = doc.AddVersion(
            "articles_v2.pdf",
            "application/pdf",
            2048,
            "storage/doc_v2.bin",
            "d41d8cd98f00b204e9800998ecf8427e",
            TestUserId);

        Assert.Equal(2, v2.VersionNumber);
        Assert.Equal(2, doc.Versions.Count);
        Assert.Equal(v2, doc.LatestVersion);
    }

    [Fact]
    public void AddVersion_WithBlankFilename_ThrowsArgumentException()
    {
        var doc = Document.Create("Statutes", DocumentType.ArticlesOfIncorporation, TestUserId);

        Assert.Throws<ArgumentException>(() =>
            doc.AddVersion("", "application/pdf", 100, "storage/path", "checksum", TestUserId));
    }

    [Fact]
    public void AddVersion_WithNegativeFileSize_ThrowsArgumentOutOfRangeException()
    {
        var doc = Document.Create("Statutes", DocumentType.ArticlesOfIncorporation, TestUserId);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            doc.AddVersion("file.pdf", "application/pdf", -5, "storage/path", "checksum", TestUserId));
    }
}
