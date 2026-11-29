using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;

namespace SnmpDeviceMonitor.Core;

public interface ISnmpClient
{
    Task<IReadOnlyList<Variable>> GetAsync(
        SnmpDevice device,
        IReadOnlyList<ObjectIdentifier> oids,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Thin async wrapper over SharpSnmpLib for SNMP v2c.
/// SharpSnmpLib's async API has no timeout: over UDP, a request that never gets
/// a reply waits forever. We own the socket and close it when the timeout fires,
/// which aborts the pending receive.
/// </summary>
public sealed class SnmpClient(TimeSpan timeout) : ISnmpClient
{
    public async Task<IReadOnlyList<Variable>> GetAsync(
        SnmpDevice device,
        IReadOnlyList<ObjectIdentifier> oids,
        CancellationToken cancellationToken = default)
    {
        var request = new GetRequestMessage(
            Messenger.NextRequestId,
            VersionCode.V2,
            new OctetString(device.Community),
            oids.Select(oid => new Variable(oid)).ToList());

        var response = await SendAsync(device, request, cancellationToken).ConfigureAwait(false);

        var pdu = response.Pdu();
        if (pdu.ErrorStatus.ToInt32() != 0)
        {
            throw ErrorException.Create($"{device.Name} returned an SNMP error", device.Endpoint.Address, response);
        }

        return pdu.Variables.ToList();
    }

    private async Task<ISnmpMessage> SendAsync(SnmpDevice device, ISnmpMessage request, CancellationToken cancellationToken)
    {
        using var socket = device.Endpoint.GetSocket();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);

        // When the token fires (our timeout or the caller's cancellation), close the socket.
        using var registration = timeoutCts.Token.Register(socket.Dispose);

        try
        {
            return await request.GetResponseAsync(device.Endpoint, socket).ConfigureAwait(false);
        }
        catch (Exception) when (timeoutCts.IsCancellationRequested)
        {
            cancellationToken.ThrowIfCancellationRequested(); // the caller cancelled
            throw new SnmpTimeoutException(device, timeout);  // our timeout fired
        }
    }
}