using SalesforceAPI;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<SalesforceConfiguration>()
    .Bind(builder.Configuration.GetSection("Salesforce"))
    .Validate(configuration =>
        !string.IsNullOrWhiteSpace(configuration.ClientId)
        && !string.IsNullOrWhiteSpace(configuration.ClientSecret)
        && !string.IsNullOrWhiteSpace(configuration.Username)
        && !string.IsNullOrWhiteSpace(configuration.Password)
        && !string.IsNullOrWhiteSpace(configuration.SecurityToken),
        "All Salesforce credentials (ClientId, ClientSecret, Username, Password, SecurityToken) must be configured.")
    .ValidateOnStart();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddTransient<SalesforceService>();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
