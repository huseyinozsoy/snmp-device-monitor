using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;

namespace SnmpDeviceMonitor.Core;

public interface ISnmpClient
{
    Task<IReadOnlyList<Variable>> GetAsync(
        SnmpDevice device,
        IReadOnlyList<ObjectIdentifier> oids,
        CancellationToken cancellationToken = default);

    /// <summary>Returns every value under <paramref name="subtree"/>, in OID order.</summary>
    Task<IReadOnlyList<Variable>> WalkAsync(
        SnmpDevice device,
        ObjectIdentifier subtree,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Thin async wrapper over SharpSnmpLib for SNMP v2c.
/// SharpSnmpLib's async API has no timeout: over UDP, a request that never gets
/// a reply waits forever. We own the socket and close it when the timeout fires,
/// which aborts the pending receive.
/// </summary>
public sealed class SnmpClient(TimeSpan timeout, int maxRepetitions = 25) : ISnmpClient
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
        return EnsureSuccess(device, response).Variables.ToList();
    }

    /// <summary>
    /// Walks a subtree with GETBULK: each request asks for the next
    /// <c>maxRepetitions</c> values after the last OID we received, until the
    /// agent's answers leave the subtree.
    /// </summary>
    public async Task<IReadOnlyList<Variable>> WalkAsync(
        SnmpDevice device,
        ObjectIdentifier subtree,
        CancellationToken cancellationToken = default)
    {
        var result = new List<Variable>();
        var next = subtree;

        while (true)
        {
            var request = new GetBulkRequestMessage(
                Messenger.NextRequestId,
                VersionCode.V2,
                new OctetString(device.Community),
                nonRepeaters: 0,
                maxRepetitions,
                [new Variable(next)]);

            var response = await SendAsync(device, request, cancellationToken).ConfigureAwait(false);
            var variables = EnsureSuccess(device, response).Variables;

            if (variables.Count == 0)
            {
                return result;
            }

            foreach (var variable in variables)
            {
                // The agent keeps going past our subtree, into whatever comes next in its tree.
                if (variable.Data.TypeCode == SnmpType.EndOfMibView || !IsInSubtree(variable.Id, subtree))
                {
                    return result;
                }

                result.Add(variable);
            }

            next = variables[^1].Id;
        }
    }

    private static ISnmpPdu EnsureSuccess(SnmpDevice device, ISnmpMessage response)
    {
        var pdu = response.Pdu();
        if (pdu.ErrorStatus.ToInt32() != 0)
        {
            throw ErrorException.Create($"{device.Name} returned an SNMP error", device.Endpoint.Address, response);
        }

        return pdu;
    }

    private static bool IsInSubtree(ObjectIdentifier oid, ObjectIdentifier subtree)
    {
        var oidParts = oid.ToNumerical();
        var subtreeParts = subtree.ToNumerical();
        return oidParts.Length > subtreeParts.Length
            && oidParts.AsSpan(0, subtreeParts.Length).SequenceEqual(subtreeParts);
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