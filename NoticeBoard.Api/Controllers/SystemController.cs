using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using NoticeBoard.Application.Dto.Responses;

namespace NoticeBoard.Api.Controllers;

[ApiController]
[Route("api/system")]
public class SystemController(IConfiguration configuration) : ControllerBase
{
    private static readonly string InstanceId = Guid.NewGuid().ToString("N");

    [HttpGet("info")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<SystemInfoResponse> GetInfo()
    {
        var version = configuration["BACKEND_VERSION"];
        if (string.IsNullOrWhiteSpace(version))
        {
            version = typeof(SystemController).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "1.0.0";
        }

        var replicaId = configuration["REPLICA_ID"];
        if (string.IsNullOrWhiteSpace(replicaId))
            replicaId = InstanceId;

        return Ok(new SystemInfoResponse(version, replicaId));
    }
}
