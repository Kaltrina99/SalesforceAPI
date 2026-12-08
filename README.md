# SalesforceAPI

An ASP.NET Core API that imports CSV and tab-separated files as Salesforce records.

## Requirements

.NET 10 SDK and Salesforce API credentials for a user with permission to create records for the target object.

## Configure credentials

Salesforce credentials are required at startup and must not be added to tracked settings files.
Credentials previously committed to this repository must be rotated in Salesforce; removing them
from the current files does not remove them from Git history.

For local development, store them in .NET User Secrets from the `SalesforceAPI` directory:

```powershell
dotnet user-secrets set "Salesforce:ClientId" "<connected-app-client-id>"
dotnet user-secrets set "Salesforce:ClientSecret" "<connected-app-client-secret>"
dotnet user-secrets set "Salesforce:Username" "<salesforce-username>"
dotnet user-secrets set "Salesforce:Password" "<salesforce-password>"
dotnet user-secrets set "Salesforce:SecurityToken" "<salesforce-security-token>"
```

In production, provide these settings through the deployment platform's secret manager as environment variables:
`Salesforce__ClientId`, `Salesforce__ClientSecret`, `Salesforce__Username`, `Salesforce__Password`, and
`Salesforce__SecurityToken`. Do not put credentials in source control or logs.

## Run

```powershell
dotnet run --project SalesforceAPI
```

Swagger UI is available in the Development environment.

## Import endpoint

`POST /api/salesforce/uploadcsv` accepts a multipart form upload with the file field named `file`.
Use a `.csv` file for comma-separated data or `.tsv` for tab-separated data; the filename without its
extension must be the Salesforce object API name (for example, `Contact.csv`). The first row must
contain unique, non-empty Salesforce field API names, followed by at least one data row. Object and
field names must start with a letter and contain only letters, digits, or underscores. Files are limited
to 10 MB. A successful response reports the number of records submitted; invalid input returns HTTP 400,
and Salesforce failures return a sanitized HTTP 502 response.
