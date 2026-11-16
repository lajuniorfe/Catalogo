using Catalogo.AppService.Jogos.DTOs.Requests;
using Catalogo.AppService.Jogos.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

namespace Catalogo.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class JogoController : ControllerBase
    {
        private readonly IJogoAppService _jogoAppService;
        private readonly IDistributedCache _cache;

        private const string CacheKey = "jogos:listagem";

        public JogoController(
            IJogoAppService jogoAppService,
            IDistributedCache cache)
        {
            _jogoAppService = jogoAppService;
            _cache = cache;
        }

        [HttpPost]
        public async Task<IActionResult> CadastrarJogo(
            [FromBody] JogoRequest request)
        {
            await _jogoAppService.CadastrarJogo(request);

            await _cache.RemoveAsync(CacheKey);

            return Created();
        }

        [HttpGet("id")]
        public IActionResult RetornarJogo(Guid id)
        {
            return Ok(_jogoAppService.BuscarJogo(id));
        }

        [HttpGet]
        public async Task<IActionResult> RetornarJogos()
        {
            var jogosCache = await _cache.GetStringAsync(CacheKey);

            if (jogosCache != null)
                return Content(jogosCache, "application/json");

            var jogos = await _jogoAppService.ListarJogos();

            var json = System.Text.Json.JsonSerializer.Serialize(jogos);

            await _cache.SetStringAsync(
                CacheKey,
                json,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                });

            return Ok(jogos);
        }

        [HttpGet("search")]
        public async Task<IActionResult> PesquisarJogos(
            [FromQuery] string termo)
        {
            var resultado = await _jogoAppService.PesquisarJogos(termo);

            return Ok(resultado);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> EditarJogo(Guid id, [FromBody] JogoRequest request)
        {
            await _jogoAppService.EditarJogo(id, request);

            await _cache.RemoveAsync(CacheKey);

            return NoContent();
        }
    }
}