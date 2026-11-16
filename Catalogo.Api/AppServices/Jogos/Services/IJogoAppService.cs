using Catalogo.AppService.Jogos.DTOs.Requests;
using Catalogo.AppService.Jogos.DTOs.Responses;

namespace Catalogo.AppService.Jogos.Services
{
    public interface IJogoAppService
    {
        JogoResponse BuscarJogo(Guid id);

        Task CadastrarJogo(JogoRequest request);

        Task<IList<JogoResponse>> ListarJogos();

        Task<IList<JogoResponse>> PesquisarJogos(string termo);

        Task EditarJogo(Guid id, JogoRequest request);
    }
}