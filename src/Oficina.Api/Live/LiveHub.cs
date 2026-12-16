using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Oficina.Api.Live;

[Authorize]
public class LiveHub : Hub
{
    public const string Path = "/api/live";
    public const string Changed = "changed";
}
