namespace Fulfillment.UnitTests;

using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Fulfillment.Application.Interfaces.Shipping;
using Fulfillment.Application.Services.Shipping;
using Fulfillment.Domain.Entities;
using Fulfillment.Infrastructure.Carriers.Ghn;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

public class GhnGatewayFeeFallbackTests
{
    private static CarrierFeeCalculationRequest CreateRequest(int weight = 500) =>
        new(
            FromAddress: new ShippingAddress("Sender", "0901234567", "123 Sender", "20804", DistrictId: 1442),
            ToAddress: new ShippingAddress("Receiver", "0909876543", "456 Receiver", "20805", DistrictId: 1450),
            TotalWeightInGrams: weight
        );

    private sealed class DelegatingHandlerStub(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handlerFunc)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            handlerFunc(request, cancellationToken);
    }

    [Fact]
    public async Task CalculateFeeAsync_WhenTokenIsMissing_ReturnsDefault31kFallback()
    {
        var options = Options.Create(new GhnOptions
        {
            Token = "",
            BaseUrl = "https://dev-online-gateway.ghn.vn"
        });
        var httpClient = new HttpClient(new DelegatingHandlerStub((_, _) =>
            throw new InvalidOperationException("Should not be called")))
        {
            BaseAddress = new Uri(options.Value.BaseUrl)
        };
        var gateway = new GhnGateway(options, NullLogger<GhnGateway>.Instance, httpClient);

        var result = await gateway.CalculateFeeAsync(CreateRequest());

        result.TotalFee.Should().Be(31000.00m);
        result.ServiceCode.Should().Be("GHN_DEFAULT");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "Internal server error")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Service unavailable")]
    [InlineData(HttpStatusCode.Unauthorized, "Unauthorized")]
    [InlineData(HttpStatusCode.BadRequest, "Bad request")]
    public async Task CalculateFeeAsync_WhenGhnReturnsHttpError_ReturnsDefault31kFallback(HttpStatusCode statusCode, string content)
    {
        var options = Options.Create(new GhnOptions
        {
            Token = "test-token",
            ShopId = "123",
            BaseUrl = "https://dev-online-gateway.ghn.vn"
        });
        var httpClient = new HttpClient(new DelegatingHandlerStub((_, _) =>
            Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content)
            })))
        {
            BaseAddress = new Uri(options.Value.BaseUrl)
        };
        var gateway = new GhnGateway(options, NullLogger<GhnGateway>.Instance, httpClient);

        var result = await gateway.CalculateFeeAsync(CreateRequest());

        result.TotalFee.Should().Be(31000.00m);
        result.ServiceCode.Should().Be("GHN_DEFAULT");
    }

    [Fact]
    public async Task CalculateFeeAsync_WhenGhnReturnsNon200CodeInBody_ReturnsDefault31kFallback()
    {
        var options = Options.Create(new GhnOptions
        {
            Token = "test-token",
            ShopId = "123",
            BaseUrl = "https://dev-online-gateway.ghn.vn"
        });
        var responseBody = JsonSerializer.Serialize(new
        {
            code = 400,
            message = "to ward not found",
            data = (object?)null
        });
        var httpClient = new HttpClient(new DelegatingHandlerStub((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, System.Text.Encoding.UTF8, "application/json")
            })))
        {
            BaseAddress = new Uri(options.Value.BaseUrl)
        };
        var gateway = new GhnGateway(options, NullLogger<GhnGateway>.Instance, httpClient);

        var result = await gateway.CalculateFeeAsync(CreateRequest());

        result.TotalFee.Should().Be(31000.00m);
        result.ServiceCode.Should().Be("GHN_DEFAULT");
    }

    [Fact]
    public async Task CalculateFeeAsync_WhenNetworkFails_ReturnsDefault31kFallback()
    {
        var options = Options.Create(new GhnOptions
        {
            Token = "test-token",
            ShopId = "123",
            BaseUrl = "https://dev-online-gateway.ghn.vn"
        });
        var httpClient = new HttpClient(new DelegatingHandlerStub((_, _) =>
            throw new HttpRequestException("Connection refused")))
        {
            BaseAddress = new Uri(options.Value.BaseUrl)
        };
        var gateway = new GhnGateway(options, NullLogger<GhnGateway>.Instance, httpClient);

        var result = await gateway.CalculateFeeAsync(CreateRequest());

        result.TotalFee.Should().Be(31000.00m);
        result.ServiceCode.Should().Be("GHN_DEFAULT");
    }

    [Fact]
    public async Task CalculateFeeAsync_WhenGhnSucceeds_ReturnsActualCalculatedFee()
    {
        var options = Options.Create(new GhnOptions
        {
            Token = "test-token",
            ShopId = "123",
            BaseUrl = "https://dev-online-gateway.ghn.vn"
        });
        var responseBody = JsonSerializer.Serialize(new
        {
            code = 200,
            message = "Success",
            data = new
            {
                total = 20900m,
                service_fee = 20900m
            }
        });
        var httpClient = new HttpClient(new DelegatingHandlerStub((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, System.Text.Encoding.UTF8, "application/json")
            })))
        {
            BaseAddress = new Uri(options.Value.BaseUrl)
        };
        var gateway = new GhnGateway(options, NullLogger<GhnGateway>.Instance, httpClient);

        var result = await gateway.CalculateFeeAsync(CreateRequest());

        result.TotalFee.Should().Be(20900m);
        result.ServiceCode.Should().Be("GHN_STANDARD");
    }
}
