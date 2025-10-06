using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FiancaAluguel.Service;

public static class PdfGenerator
{
    public static byte[] RenderHtmlToPdf(string html)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var bytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(20);
                page.Content().MinimalBox().Background(Colors.White).Padding(0).Component(new HtmlContentComponent(html));
            });
        }).GeneratePdf();

        return bytes;
    }
}

internal class HtmlContentComponent : IComponent
{
    private readonly string _html;
    public HtmlContentComponent(string html) { _html = html; }
    public void Compose(IContainer container)
    {
        container.Element(ComposeHtml);
    }

    private void ComposeHtml(IContainer container)
    {
        // Fallback: render as plain text if Html() extension is unavailable
        container.Text(_html).FontSize(10);
    }
}


