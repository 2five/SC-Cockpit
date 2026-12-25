using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Core;
using Grpc.Net.Client;
using Sc.Game.Telemetry.V1;

namespace SC_Cockpit.Services;

public class TelemetryService : IDisposable
{
    private GrpcChannel? _channel;
    private GameTelemetryService.GameTelemetryServiceClient? _client;
    private Metadata? _headers;
    private CancellationTokenSource? _cts;

    public event Action<TelemetryStreamResponse>? FrameReceived;
    public event Action<string>? ConnectionStateChanged;

    public bool IsConnected { get; private set; }

    public void Start(string passphrase, string serverAddress = "http://127.0.0.1:2942")
    {
        Stop();

        _channel = GrpcChannel.ForAddress(serverAddress);
        _client = new GameTelemetryService.GameTelemetryServiceClient(_channel);
        _headers = new Metadata
        {
            { "authorization", $"Bearer {passphrase}" }
        };

        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _ = Task.Run(() => RunStreamLoopAsync(token), token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;

        IsConnected = false;

        _channel?.Dispose();
        _channel = null;
        _client = null;
        _headers = null;
    }

    private async Task RunStreamLoopAsync(CancellationToken token)
    {
        if (_client is null || _headers is null)
            return;

        while (!token.IsCancellationRequested)
        {
            try
            {
                ConnectionStateChanged?.Invoke("Verbinde mit Star Citizen...");

                using var call = _client.TelemetryStream(
                    new TelemetryStreamRequest(),
                    headers: _headers,
                    cancellationToken: token);

                IsConnected = true;
                ConnectionStateChanged?.Invoke("Verbunden");

                await foreach (var frame in call.ResponseStream.ReadAllAsync(token))
                {
                    FrameReceived?.Invoke(frame);
                }
            }
            catch (RpcException ex) when (!token.IsCancellationRequested)
            {
                IsConnected = false;

                var message = ex.StatusCode switch
                {
                    StatusCode.Unauthenticated => "Passphrase falsch oder abgelaufen (UNAUTHENTICATED)",
                    StatusCode.ResourceExhausted => "Zu viele Fehlversuche – kurze Sperre (RESOURCE_EXHAUSTED)",
                    StatusCode.Unavailable => "Star Citizen oder Telemetry API nicht erreichbar (UNAVAILABLE)",
                    _ => $"Getrennt ({ex.StatusCode})"
                };

                ConnectionStateChanged?.Invoke($"{message} – neuer Versuch in 2s...");
                await Task.Delay(2000, token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task<TriggerGameActionResponse?> TriggerActionAsync(
        string actionName,
        uint? holdMs = null,
        CancellationToken cancellationToken = default)
    {
        if (_client is null || _headers is null)
            return null;

        var request = new TriggerGameActionRequest
        {
            ActionName = actionName
        };

        if (holdMs.HasValue && holdMs.Value > 0)
        {
            request.HoldMs = holdMs.Value;
        }

        return await _client.TriggerGameActionAsync(
            request,
            headers: _headers,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<TriggerableAction>> ListActionsAsync(
        CancellationToken cancellationToken = default)
    {
        if (_client is null || _headers is null)
            return Array.Empty<TriggerableAction>();

        var response = await _client.ListTriggerableActionsAsync(
            new ListTriggerableActionsRequest(),
            headers: _headers,
            cancellationToken: cancellationToken);

        return response.Actions;
    }

    public void Dispose() => Stop();
}