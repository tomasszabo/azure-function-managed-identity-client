// Use of this source code is governed by an MIT-style
// license that can be found in the LICENSE file or at
// https://opensource.org/licenses/MIT.

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net.Http.Headers;
using Azure.Identity;
using Azure.Core;
using System.Net.Http;
using Azure.Core.Diagnostics;

namespace ManagedIdentity
{
	public static class IdentityTest
	{
		[FunctionName("IdentityTest")]
		public static async Task<IActionResult> Run(
				[HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)] HttpRequest req,
				ILogger log)
		{
			log.LogInformation("C# HTTP trigger function processed a request.");

			var managedIdentityClientId = Environment.GetEnvironmentVariable("ManagedIdentityClientId");
			string accessToken = null;

			log.LogInformation("Getting token for managed identity {0}", managedIdentityClientId);

			try
			{
				//Enable Azure.Identity logging
				//using AzureEventSourceListener listener = AzureEventSourceListener.CreateConsoleLogger();

				var credential = new ManagedIdentityCredential(clientId: managedIdentityClientId);
				var token = await credential.GetTokenAsync(
						new TokenRequestContext(scopes: new string[] { managedIdentityClientId + "/.default" }) {}
					);
				accessToken = token.Token.ToString();

				//TODO: Implement token caching!
			}
			catch (Exception ex)
			{
				log.LogError("Error getting token {0}", ex.Message);
			}

			log.LogInformation("Received accessToken {0}", accessToken ?? "null");
			log.LogInformation("Calling APIM");

			var apiKey = Environment.GetEnvironmentVariable("SubscriptionKey");
			var apiUrl = "https://apim-dev-test-02.azure-api.net/app/users2";

			var httpClient = new HttpClient();
			httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
			httpClient.DefaultRequestHeaders.Add("Ocp-Apim-Subscription-Key", apiKey);

			var response = await httpClient.GetAsync(apiUrl);
			var responseMessage = await response.Content.ReadAsStringAsync();

			log.LogInformation("Returning response");

			return new OkObjectResult(responseMessage);
		}
	}
}
