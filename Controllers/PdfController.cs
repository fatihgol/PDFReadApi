using Microsoft.AspNetCore.Mvc;
using PDFReadApi.Models;
using PDFReadApi.Services;

namespace PDFReadApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PdfController : ControllerBase
{
    private readonly IPdfAnalyzerService _pdfAnalyzerService;
    private readonly ILogger<PdfController> _logger;

    public PdfController(IPdfAnalyzerService pdfAnalyzerService, ILogger<PdfController> logger)
    {
        _pdfAnalyzerService = pdfAnalyzerService;
        _logger = logger;
    }

    /// <summary>
    /// Analyzes a PDF file and extracts text, tables, and images
    /// </summary>
    /// <param name="file">The PDF file to analyze</param>
    /// <returns>Analysis results including text, tables, and images in JSON format</returns>
    [HttpPost("analyze")]
    [ProducesResponseType(typeof(PdfAnalysisResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AnalyzePdf(IFormFile file)
    {
        try
        {
            // Validate file
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { error = "No file uploaded or file is empty" });
            }

            // Validate file extension
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension != ".pdf")
            {
                return BadRequest(new { error = "Only PDF files are allowed" });
            }

            // Validate file size (50 MB limit)
            if (file.Length > 52428800)
            {
                return BadRequest(new { error = "File size exceeds 50 MB limit" });
            }

            _logger.LogInformation("Processing PDF file: {FileName}, Size: {FileSize} bytes",
                file.FileName, file.Length);

            // Process the PDF
            using var stream = file.OpenReadStream();
            var result = await _pdfAnalyzerService.AnalyzePdfAsync(stream, file.FileName);

            _logger.LogInformation("Successfully processed PDF: {FileName}, Pages: {PageCount}, Tables: {TableCount}, Images: {ImageCount}",
                file.FileName, result.TotalPages, result.Tables.Count, result.Images.Count);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing PDF file: {FileName}", file?.FileName);
            return StatusCode(500, new { error = "An error occurred while processing the PDF", details = ex.Message });
        }
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult HealthCheck()
    {
        return Ok(new { status = "healthy", service = "PDF Read API", version = "1.0.0" });
    }

    /// <summary>
    /// Get API information
    /// </summary>
    [HttpGet("info")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetInfo()
    {
        return Ok(new
        {
            name = "PDF Read API",
            version = "1.0.0",
            description = "API for extracting text, tables, and images from PDF files",
            endpoints = new[]
            {
                new { method = "POST", path = "/api/pdf/analyze", description = "Analyze a PDF file" },
                new { method = "GET", path = "/api/pdf/health", description = "Health check" },
                new { method = "GET", path = "/api/pdf/info", description = "API information" }
            },
            maxFileSize = "50 MB",
            supportedFormats = new[] { "PDF" }
        });
    }
}
