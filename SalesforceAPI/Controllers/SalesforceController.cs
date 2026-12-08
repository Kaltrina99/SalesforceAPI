using CsvHelper;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SalesforceAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SalesforceController : ControllerBase
    {
        private const long MaxFileSizeBytes = 10 * 1024 * 1024;
        private static readonly Regex ApiNamePattern = new(@"\A[A-Za-z][A-Za-z0-9_]*\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private readonly SalesforceService _salesforceService;
        private readonly ILogger<SalesforceController> _logger;

        public SalesforceController(SalesforceService salesforceService, ILogger<SalesforceController> logger)
        {
            _salesforceService = salesforceService;
            _logger = logger;
        }

        [HttpPost("uploadcsv")]
        [RequestSizeLimit(MaxFileSizeBytes + 64 * 1024)]
        public async Task<IActionResult> UploadCSV([FromForm] IFormFile? file)
        {
            if (file is null || file.Length == 0)
            {
                return BadRequest(new { error = "A non-empty CSV or TSV file is required." });
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return BadRequest(new { error = "The file must not exceed 10 MB." });
            }

            var extension = Path.GetExtension(file.FileName);
            if (!string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(extension, ".tsv", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { error = "Only .csv and .tsv files are supported." });
            }

            var objectName = Path.GetFileNameWithoutExtension(file.FileName);
            if (!IsValidApiName(objectName))
            {
                return BadRequest(new { error = "The filename must be a valid Salesforce object API name." });
            }

            var delimiter = string.Equals(extension, ".tsv", StringComparison.OrdinalIgnoreCase) ? "\t" : ",";
            var records = new List<Dictionary<string, object>>();

            try
            {
                using var reader = new StreamReader(file.OpenReadStream());
                using var csv = new CsvReader(reader, new CsvHelper.Configuration.CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    Delimiter = delimiter
                });

                if (!csv.Read() || !csv.ReadHeader() || csv.HeaderRecord is null || csv.HeaderRecord.Length == 0)
                {
                    return BadRequest(new { error = "The file must contain a header row and at least one data row." });
                }

                var headers = csv.HeaderRecord;
                if (headers.Any(string.IsNullOrWhiteSpace))
                {
                    return BadRequest(new { error = "Headers must not be empty." });
                }

                if (headers.Distinct(StringComparer.OrdinalIgnoreCase).Count() != headers.Length)
                {
                    return BadRequest(new { error = "Headers must be unique." });
                }

                if (headers.Any(header => !IsValidApiName(header)))
                {
                    return BadRequest(new { error = "Each header must be a valid Salesforce field API name." });
                }

                while (csv.Read())
                {
                    if (csv.Parser.Count != headers.Length)
                    {
                        return BadRequest(new { error = "Each data row must contain the same number of fields as the header." });
                    }

                    var fields = new Dictionary<string, object>(headers.Length, StringComparer.Ordinal);
                    var hasData = false;
                    for (var index = 0; index < headers.Length; index++)
                    {
                        var value = csv.GetField(index) ?? string.Empty;
                        fields.Add(headers[index], value);
                        hasData |= !string.IsNullOrWhiteSpace(value);
                    }

                    if (!hasData)
                    {
                        return BadRequest(new { error = "Each data row must contain at least one non-empty field." });
                    }

                    records.Add(fields);
                }

                if (records.Count == 0)
                {
                    return BadRequest(new { error = "The file must contain at least one data row." });
                }
            }
            catch (CsvHelperException)
            {
                return BadRequest(new { error = "The file could not be parsed. Check its delimiter, headers, and row format." });
            }
            catch (IOException exception)
            {
                _logger.LogWarning(exception, "The uploaded file could not be read.");
                return BadRequest(new { error = "The uploaded file could not be read." });
            }

            try
            {
                await _salesforceService.CreateCustomObjectsAsync(objectName, records);
                return Ok(new { message = "File processed successfully.", recordsCreated = records.Count });
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Salesforce import failed for object {ObjectName}.", objectName);
                return StatusCode(StatusCodes.Status502BadGateway, new { error = "Salesforce could not process the import. Please try again later." });
            }
        }

        private static bool IsValidApiName(string name) => ApiNamePattern.IsMatch(name);
    }
}
