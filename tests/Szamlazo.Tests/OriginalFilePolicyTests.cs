using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;
using Szamlazo.Infrastructure.Documents;
using Xunit;

namespace Szamlazo.Tests;

public sealed class OriginalFilePolicyTests
{
    [Fact]
    public void Filename_is_metadata_and_never_part_of_the_physical_path()
    {
        var type = OriginalFilePolicy.Inspect("../../bank/receipt.pdf", "%PDF-1.7"u8);
        var document = new StoredDocument(Guid.NewGuid(), "owner/../other", type.Name, type.Extension, type.ContentType, 8, type.Source, DateTime.UtcNow);
        var root = Path.Combine(Path.GetTempPath(), "private-originals-policy");
        var path = new PrivateOriginalFiles(root).PathFor(document);
        Assert.StartsWith(Path.GetFullPath(Path.Combine(root, "originals")) + Path.DirectorySeparatorChar, path);
        Assert.DoesNotContain("receipt", path);
        Assert.DoesNotContain("owner", path);
        Assert.Equal("receipt.pdf", type.Name);
    }

    [Theory]
    [InlineData(".jpg")]
    [InlineData(".pdf")]
    [InlineData(".xlsx")]
    [InlineData(".exe")]
    public void Unsupported_or_disguised_files_are_rejected(string extension) =>
        Assert.Throws<InvalidDataException>(() => OriginalFilePolicy.Inspect("fake" + extension, "executable data"u8));

    [Fact]
    public void Expired_or_deleting_originals_cannot_be_attached_and_scope_cannot_change()
    {
        var now = DateTime.UtcNow;
        var expired = NewDocument(now);
        Assert.Throws<InvalidOperationException>(() => expired.Attach(null, now.AddHours(24)));
        var deleting = NewDocument(now);
        deleting.MarkDeleting();
        Assert.Throws<InvalidOperationException>(() => deleting.Attach(null, now));
        var attached = NewDocument(now);
        attached.Attach(null, now);
        attached.Attach(null, now.AddDays(10));
        Assert.Throws<InvalidOperationException>(() => attached.Attach(Guid.NewGuid(), now));
    }
    private static StoredDocument NewDocument(DateTime now) => new(Guid.NewGuid(), "owner", "receipt.pdf", ".pdf", "application/pdf", 100, ExpenseSource.Pdf, now);
}
