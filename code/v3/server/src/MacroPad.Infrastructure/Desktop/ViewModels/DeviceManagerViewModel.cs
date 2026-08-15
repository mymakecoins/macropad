using MacroPad.Application.Access;

namespace MacroPad.Infrastructure.Desktop.ViewModels;

public sealed record DeviceItemViewModel(
    Guid Id,
    string Name,
    Guid InstallationId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LastSeenAtUtc,
    bool IsRevoked);

public sealed class DeviceManagerViewModel(
    ListDevicesHandler listHandler,
    RevokeDeviceHandler revokeHandler)
{
    public List<DeviceItemViewModel> Devices { get; private set; } = [];

    public async Task LoadDevicesAsync(CancellationToken ct)
    {
        var domainDevices = await listHandler.HandleAsync(ct);
        Devices = domainDevices.Select(d => new DeviceItemViewModel(
            d.Id,
            d.Name,
            d.InstallationId,
            d.CreatedAtUtc,
            d.LastSeenAtUtc,
            d.IsRevoked
        )).ToList();
    }

    public async Task RevokeDeviceAsync(Guid deviceId, CancellationToken ct)
    {
        await revokeHandler.HandleAsync(deviceId, ct);
        await LoadDevicesAsync(ct);
    }
}
