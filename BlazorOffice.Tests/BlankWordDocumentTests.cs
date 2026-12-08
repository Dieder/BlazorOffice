using Shiny.Controls.Office.Document;
using Xunit;

namespace BlazorOffice.Tests;

public class BlankWordDocumentTests
{
    [Fact]
    public async Task BlankTemplateOpensAsAnEditableEmptyDocument()
    {
        using var stream = WordTemplates.Create("blank");
        using var document = await WordDocument.OpenAsync(stream, editable: true);

        Assert.True(document.IsEditable);
        Assert.False(document.IsDirty);
        Assert.Equal(string.Empty, document.PlainText);
    }
}
