using System.Net;
using NJsonSchema;
using Reqnroll;
using RestSharp;
using Shouldly;

namespace Api.FunctionalTests.StepDefinitions;

[Binding]
public sealed class ApiStepDefinitions
{
    private readonly RestClient _client;
    private RestResponse? _response;

    public ApiStepDefinitions()
    {
        var baseUrl = Environment.GetEnvironmentVariable("API_BASE_URL");
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = "http://localhost:5108";
        }

        _client = new RestClient(new RestClientOptions(baseUrl)
        {
            ThrowOnAnyError = false
        });
    }

    [Given("I send a GET request to {string}")]
    public async Task SendGetRequest(string path)
    {
        var response = await _client.ExecuteAsync(new RestRequest(path, Method.Get));
        if (response.StatusCode == 0)
        {
            var error = response.ErrorMessage
                ?? response.ErrorException?.Message
                ?? "No HTTP response was received.";
            throw new HttpRequestException(
                $"The request to '{path}' failed: {error}",
                response.ErrorException);
        }

        _response = response;
    }

    [Then("the response status code should be {int}")]
    public void CheckStatusCode(int statusCode)
    {
        GetResponse().StatusCode.ShouldBe((HttpStatusCode)statusCode);
    }

    [Then("the response Content-Type should be {string}")]
    public void CheckContentType(string contentType)
    {
        GetResponse().ContentType.ShouldStartWith(contentType);
    }

    [Then("the response should match schema {string}")]
    public async Task CheckSchema(string schemaFileName)
    {
        var responseContent = GetResponse().Content;
        responseContent.ShouldNotBeNull();

        var schemaPath = Path.Combine(AppContext.BaseDirectory, "Schemas", schemaFileName);
        var schema = await JsonSchema.FromFileAsync(schemaPath);
        schema.Validate(responseContent).ShouldBeEmpty();
    }

    private RestResponse GetResponse() =>
        _response ?? throw new InvalidOperationException("Send a request before checking the response.");
}
