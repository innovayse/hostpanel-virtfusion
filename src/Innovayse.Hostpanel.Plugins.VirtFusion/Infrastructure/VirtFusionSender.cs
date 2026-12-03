using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure;

/// <summary>
/// Sends one call on the client the host's transport provides and reads its answer, within the limits of
/// <see cref="VirtFusionLimits"/>, which <see cref="PluginHttp"/> keeps: a deadline for the headers and again for the
/// body, and a size for the body. A success is the JSON the caller asked for. An error answer is decided from its HTTP
/// status and the shape of its body alone (<see cref="VirtFusionErrors.Classify"/>): a clear, final refusal comes back
/// as a failure, everything else (a rate limit, a server error, any other status, a redirect, an answer from another
/// address, a body that is not the expected JSON, an answer that is too large or too slow, a Control Server that cannot
/// be reached) is thrown as a <see cref="VirtFusionApiException"/> that has a kind and no inner exception, because the
/// message of a transport fault holds the host and the port. It logs the label of the call and the HTTP status, and
/// nothing VirtFusion said.
/// </summary>
internal sealed class VirtFusionSender
{
    /// <summary>
    /// The media type the plugin asks VirtFusion to answer in and sends.
    /// </summary>
    private const string JsonMediaType = "application/json";

    /// <summary>
    /// The client from the host's transport; the host owns its connection pool.
    /// </summary>
    private readonly HttpClient _client;

    /// <summary>
    /// Sends a request under a deadline and reads a body up to a limit.
    /// </summary>
    private readonly PluginHttp _http;

    /// <summary>
    /// Where the Control Server answers and the token the requests are signed with.
    /// </summary>
    private readonly VirtFusionEndpoint _endpoint;

    /// <summary>
    /// Structured logger; it never receives the token, a body or VirtFusion's text.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// How much of an answer is read and for how long.
    /// </summary>
    private readonly VirtFusionLimits _limits;

    /// <summary>
    /// Initializes the sender.
    /// </summary>
    /// <param name="http">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the Control Server answers and the token to sign with.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    public VirtFusionSender(
        HttpClient http,
        VirtFusionEndpoint endpoint,
        ILogger logger,
        VirtFusionLimits limits,
        TimeProvider time)
    {
        _client = http;
        _http = new PluginHttp(time);
        _endpoint = endpoint;
        _logger = logger;
        _limits = limits;
    }

    /// <summary>
    /// Gets where the Control Server answers.
    /// </summary>
    public VirtFusionEndpoint Endpoint => _endpoint;

    /// <summary>
    /// Sends a call whose answer carries nothing the caller needs.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a clear, final refusal.</returns>
    /// <exception cref="VirtFusionApiException">The Control Server answered something that leaves the outcome unknown.</exception>
    public async Task<VirtFusionResult> SendAsync(VirtFusionCall call, CancellationToken ct)
    {
        var exchange = await ExchangeAsync(call, ct);
        return exchange.Failure is { } failure ? VirtFusionResult.Fail(failure) : VirtFusionResult.Accept();
    }

    /// <summary>
    /// Sends a call and reads the JSON it answers.
    /// </summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer, or a clear, final refusal.</returns>
    /// <exception cref="VirtFusionApiException">The Control Server answered something that leaves the outcome unknown.</exception>
    public async Task<VirtFusionResult<TWire>> SendAsync<TWire>(VirtFusionCall call, CancellationToken ct)
        where TWire : class
    {
        var exchange = await ExchangeAsync(call, ct);
        return exchange.Failure is { } failure
            ? VirtFusionResult<TWire>.Fail(failure)
            : VirtFusionResult<TWire>.Accept(Read<TWire>(call, exchange.Value));
    }

    /// <summary>
    /// Tells whether the body of an error answer has the shape of a VirtFusion error: a JSON object with a <c>msg</c>
    /// text or an <c>errors</c> member.
    /// </summary>
    /// <param name="text">The body, which may be anything: a proxy can answer in its own words.</param>
    /// <returns><see langword="true"/> for VirtFusion's error shape.</returns>
    private static bool IsVendorError(string text)
    {
        try
        {
            var error = JsonSerializer.Deserialize<VirtFusionErrorWire>(text, VirtFusionJson.Options);
            return error is not null && (error.Msg is not null || error.Errors is not null);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Reads the JSON of a successful answer.
    /// </summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="call">The call it answers.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The deserialized answer.</returns>
    /// <exception cref="VirtFusionApiException">The body is not the expected JSON.</exception>
    private static TWire Read<TWire>(VirtFusionCall call, VirtFusionReply reply)
        where TWire : class
    {
        try
        {
            return JsonSerializer.Deserialize<TWire>(reply.Text, VirtFusionJson.Options)
                ?? throw new VirtFusionApiException(
                    VirtFusionApiFailureKind.Unexpected,
                    call.Operation,
                    reply.Status,
                    "the answer is empty");
        }
        catch (JsonException)
        {
            throw new VirtFusionApiException(
                VirtFusionApiFailureKind.Unexpected,
                call.Operation,
                reply.Status,
                "the answer is not the expected JSON");
        }
    }

    /// <summary>
    /// Turns a fault of the HTTP helper into the plugin's own exception. This is the one place the faults are mapped.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/> when no answer had arrived.</param>
    /// <param name="exception">The fault; it holds no address, and nothing of it is logged.</param>
    /// <returns>The exception to throw.</returns>
    /// <exception cref="InvalidOperationException">The fault is of a kind the SDK did not have when this plugin was built.</exception>
    private static VirtFusionApiException Translate(VirtFusionCall call, HttpStatusCode? status, PluginHttpException exception)
    {
        switch (exception.Fault)
        {
            case PluginHttpFault.TooLarge:
                return Unexpected(call, status, "the answer is larger than the plugin reads");
            case PluginHttpFault.UnexpectedHost:
                return Unexpected(call, status, "the answer did not come from the Control Server's address");
            case PluginHttpFault.TimedOut:
                return new VirtFusionApiException(
                    VirtFusionApiFailureKind.TimedOut,
                    call.Operation,
                    "the Control Server did not answer within the deadline");
            case PluginHttpFault.Transport:
                return new VirtFusionApiException(
                    VirtFusionApiFailureKind.Unreachable,
                    call.Operation,
                    "the Control Server could not be reached or its certificate was not accepted");
            default:
                throw new InvalidOperationException("Unknown HTTP fault.");
        }
    }

    /// <summary>
    /// Builds the exception for a fault that concerns an answer, naming its HTTP status when there is one.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/>.</param>
    /// <param name="problem">The short problem.</param>
    /// <returns>The exception.</returns>
    private static VirtFusionApiException Unexpected(VirtFusionCall call, HttpStatusCode? status, string problem)
    {
        return status is { } code
            ? new VirtFusionApiException(VirtFusionApiFailureKind.Unexpected, call.Operation, code, problem)
            : new VirtFusionApiException(VirtFusionApiFailureKind.Unexpected, call.Operation, problem);
    }

    /// <summary>
    /// Makes sure an answer is not a redirect and came from the Control Server's own address. The transport the host
    /// provides may follow redirects, so the address the answer finally came from is checked, and a redirect that was
    /// not followed leaves the outcome unknown.
    /// </summary>
    /// <param name="call">The call it answers.</param>
    /// <param name="response">The answer, whose headers have been read.</param>
    /// <exception cref="VirtFusionApiException">The answer is a redirect.</exception>
    /// <exception cref="PluginHttpException">The answer came from another address.</exception>
    private void RequireOwnAnswer(VirtFusionCall call, HttpResponseMessage response)
    {
        if (response.StatusCode is >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest)
        {
            throw new VirtFusionApiException(
                VirtFusionApiFailureKind.Unexpected,
                call.Operation,
                response.StatusCode,
                "the Control Server answered with a redirect");
        }

        PluginHttp.EnsureFinalHost(response, _endpoint.BaseAddress);
    }

    /// <summary>
    /// Sends a call and reads the whole answer within the limits.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer of a success, or a clear, final refusal.</returns>
    /// <exception cref="VirtFusionApiException">
    /// The answer is not a clear refusal, comes from another address, is too large, is not complete within the deadline,
    /// or the Control Server could not be reached.
    /// </exception>
    private async Task<VirtFusionResult<VirtFusionReply>> ExchangeAsync(VirtFusionCall call, CancellationToken ct)
    {
        using var message = BuildMessage(call);
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(_client, message, _limits.Deadline, ct);
        }
        catch (PluginHttpException exception)
        {
            throw Translate(call, null, exception);
        }

        using (response)
        {
            try
            {
                RequireOwnAnswer(call, response);
                var bytes = await _http.ReadBoundedAsync(response, _limits.MaxBodyBytes, _limits.Deadline, ct);
                return Classify(call, response, Encoding.UTF8.GetString(bytes));
            }
            catch (PluginHttpException exception)
            {
                throw Translate(call, response.StatusCode, exception);
            }
        }
    }

    /// <summary>
    /// Classifies an answer that came from the Control Server: a success, a clear and final refusal, or an outcome that
    /// is unknown.
    /// </summary>
    /// <param name="call">The call it answers.</param>
    /// <param name="response">The answer, whose headers have been read.</param>
    /// <param name="text">The body.</param>
    /// <returns>The answer of a success, or a clear, final refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer is not a clear refusal.</exception>
    private VirtFusionResult<VirtFusionReply> Classify(VirtFusionCall call, HttpResponseMessage response, string text)
    {
        if (response.IsSuccessStatusCode)
        {
            return VirtFusionResult<VirtFusionReply>.Accept(new VirtFusionReply(response.StatusCode, text));
        }

        if (VirtFusionErrors.Classify(response.StatusCode, IsVendorError(text)) is { } failure)
        {
            _logger.LogWarning(
                "VirtFusion {Operation} was refused (HTTP {Status}).",
                call.Operation,
                (int)response.StatusCode);
            return VirtFusionResult<VirtFusionReply>.Fail(failure);
        }

        throw new VirtFusionApiException(
            VirtFusionErrors.KindOf(response.StatusCode),
            call.Operation,
            response.StatusCode,
            "unexpected answer");
    }

    /// <summary>
    /// Builds the request of a call, signed with the token.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The request.</returns>
    private HttpRequestMessage BuildMessage(VirtFusionCall call)
    {
        var message = new HttpRequestMessage(call.Method, _endpoint.Resolve(call.Path, call.Query));
        message.Headers.Authorization = _endpoint.Authorization();
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        if (call.Body is { } body)
        {
            message.Content = new StringContent(body, Encoding.UTF8, JsonMediaType);
        }

        return message;
    }
}
