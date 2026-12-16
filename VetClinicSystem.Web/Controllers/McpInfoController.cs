using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Kimliği doğrulanmış kullanıcıların MCP erişim token'ı üretmesini ve MCP entegrasyon bilgilerini görmesini sağlar.
/// </summary>
[Authorize]
public class McpInfoController : BaseMvcController
{
    private readonly IMcpTokenService _mcpTokenService;

    public McpInfoController(IMcpTokenService mcpTokenService)
    {
        _mcpTokenService = mcpTokenService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult GenerateToken()
    {
        ViewBag.GeneratedToken = _mcpTokenService.GenerateToken(CurrentUserId);
        return View("Index");
    }
}
