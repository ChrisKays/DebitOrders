using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DebitOrders.src.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DebitOrders.Tests.Integration
{
    /// <summary>
    /// Full tests that call the real API, from the controller all the way to the fake partner.
    /// </summary>
    public class InstructionsApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public InstructionsApiTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        private static HttpRequestMessage PostRequest(object body, string? idempotencyKey)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/instructions")
            {
                Content = JsonContent.Create(body)
            };

            if (idempotencyKey is not null)
            {
                request.Headers.Add("Idempotency-Key", idempotencyKey);
            }

            return request;
        }

        private static async Task<InstructionResponse> PollUntilAsync(
            HttpClient client, Guid id, Func<InstructionResponse, bool> predicate, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            InstructionResponse? last = null;

            while (DateTime.UtcNow < deadline)
            {
                var response = await client.GetFromJsonAsync<InstructionResponse>($"/instructions/{id}");
                last = response;
                if (response is not null && predicate(response))
                {
                    return response;
                }

                await Task.Delay(50);
            }

            Assert.Fail($"Instruction {id} did not reach the expected state in time. Last seen status: {last?.Status}");
            return null!;
        }

        [Fact]
        public async Task Submit_valid_instruction_is_created_and_eventually_accepted()
        {
            var client = _factory.CreateClient();
            var body = new { ClientReference = "CLIENT-ACCEPT", Amount = 250.00m, CollectionDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)) };

            var postResponse = await client.SendAsync(PostRequest(body, Guid.NewGuid().ToString()));

            Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
            var created = await postResponse.Content.ReadFromJsonAsync<InstructionResponse>();
            Assert.NotNull(created);

            var final = await PollUntilAsync(client, created!.Id, r => r.Status == "Accepted", TimeSpan.FromSeconds(5));
            Assert.Equal("Accepted", final.Status);
            Assert.NotNull(final.PartnerReference);
        }

        [Fact]
        public async Task Submit_missing_fields_returns_400_with_validation_errors()
        {
            var client = _factory.CreateClient();
            var body = new { ClientReference = "", Amount = -5m, CollectionDate = (DateOnly?)null };

            var response = await client.SendAsync(PostRequest(body, null));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>();
            Assert.NotNull(error);
            Assert.True(error!.Errors.Count >= 4);
        }

        [Fact]
        public async Task Repeated_idempotency_key_does_not_create_a_second_instruction()
        {
            var client = _factory.CreateClient();
            var key = Guid.NewGuid().ToString();
            var body = new { ClientReference = "CLIENT-DUP", Amount = 75m, CollectionDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)) };

            var firstResponse = await client.SendAsync(PostRequest(body, key));
            var first = await firstResponse.Content.ReadFromJsonAsync<InstructionResponse>();

            var secondResponse = await client.SendAsync(PostRequest(body, key));
            var second = await secondResponse.Content.ReadFromJsonAsync<InstructionResponse>();

            Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
            Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode); // replay, not a new creation
            Assert.Equal(first!.Id, second!.Id);
        }

        [Fact]
        public async Task Submit_with_REJECT_prefix_eventually_reaches_Rejected()
        {
            var client = _factory.CreateClient();
            var body = new { ClientReference = "REJECT-CLIENT", Amount = 10m, CollectionDate = DateOnly.FromDateTime(DateTime.UtcNow) };

            var postResponse = await client.SendAsync(PostRequest(body, Guid.NewGuid().ToString()));
            var created = await postResponse.Content.ReadFromJsonAsync<InstructionResponse>();

            var final = await PollUntilAsync(client, created!.Id, r => r.Status == "Rejected", TimeSpan.FromSeconds(5));
            Assert.Equal("Rejected", final.Status);
            Assert.NotNull(final.FailureReason);
        }

        [Fact]
        public async Task Submit_with_UNAVAILABLE_prefix_exhausts_retries_and_reaches_Failed()
        {
            var client = _factory.CreateClient();
            var body = new { ClientReference = "UNAVAILABLE-CLIENT", Amount = 10m, CollectionDate = DateOnly.FromDateTime(DateTime.UtcNow) };

            var postResponse = await client.SendAsync(PostRequest(body, Guid.NewGuid().ToString()));
            var created = await postResponse.Content.ReadFromJsonAsync<InstructionResponse>();

            var final = await PollUntilAsync(client, created!.Id, r => r.Status is "Failed", TimeSpan.FromSeconds(10));
            Assert.Equal("Failed", final.Status);
            Assert.True(final.AttemptCount >= 2);
        }

        [Fact]
        public async Task Get_unknown_id_returns_404()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync($"/instructions/{Guid.NewGuid()}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
