using PDFReadApi.Models;

namespace PDFReadApi.Services;

public interface IPdfAnalyzerService
{
    Task<PdfAnalysisResponse> AnalyzePdfAsync(Stream pdfStream, string fileName);
}
