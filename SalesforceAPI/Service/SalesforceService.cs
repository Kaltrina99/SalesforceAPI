using Microsoft.Extensions.Options;
using Salesforce.Common;
using Salesforce.Force;
using System.Collections.Generic;

namespace SalesforceAPI
{
    public class SalesforceService
    {
        private readonly SalesforceConfiguration _salesforceConfig;

        public SalesforceService(IOptions<SalesforceConfiguration> salesforceConfig)
        {
            _salesforceConfig = salesforceConfig.Value;
        }

        public async Task CreateCustomObjectsAsync(string objectName, IEnumerable<Dictionary<string, object>> records)
        {
            var auth = new AuthenticationClient();

            await auth.UsernamePasswordAsync(_salesforceConfig.ClientId, _salesforceConfig.ClientSecret, _salesforceConfig.Username, _salesforceConfig.Password + _salesforceConfig.SecurityToken);

            var client = new ForceClient(auth.InstanceUrl, auth.AccessToken, auth.ApiVersion);

            foreach (var record in records)
            {
                await client.CreateAsync(objectName, record);
            }
        }
    }
}
