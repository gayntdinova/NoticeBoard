using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using NoticeBoard.Api.Extensions;
using NoticeBoard.Application.Dto.Requests;
using NoticeBoard.Application.Dto.Responses;
using NoticeBoard.Application.Services;

namespace NoticeBoard.Api.Controllers;

[ApiController]
[Route("api/advertisements")]
public class AdvertisementsController(IAdvertisementService advertisementService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AdvertisementsResponse>> GetAll(
        [FromQuery] GetAdvertisementsRequest request)
    {
        var result = await advertisementService.GetAllAsync(request);
        return result.ToActionResult();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<AdvertisementResponse>> GetById(
        [FromRoute] Guid id)
    {
        var result = await advertisementService.GetByIdAsync(id);
        return result.ToActionResult();
    }

    [HttpPost]
    public async Task<ActionResult<CreateAdvertisementResponse>> Create(
        [FromBody] CreateAdvertisementRequest request)
    {
        var result = await advertisementService.CreateAsync(request);
        return result.ToActionResult();
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(
        [FromRoute] Guid id,
        [FromHeader(Name = "X-Edit-Key"), Required] string editKey,
        [FromBody] UpdateAdvertisementRequest request)
    {
        var result = await advertisementService.UpdateAsync(id, editKey, request);
        return result.ToActionResult();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(
        [FromRoute] Guid id,
        [FromHeader(Name = "X-Edit-Key"), Required] string editKey)
    {
        var result = await advertisementService.DeleteAsync(id, editKey);
        return result.ToActionResult();
    }
}
