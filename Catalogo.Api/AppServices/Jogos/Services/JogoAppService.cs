using Catalogo.Api.Infra.Elasticsearch;
using Catalogo.AppService.Jogos.DTOs.Requests;
using Catalogo.AppService.Jogos.DTOs.Responses;
using Catalogo.Dominio.Jogos;
using Catalogo.Dominio.Jogos.Repository;
using Catalogo.Infra.Logger;
using Elastic.Clients.Elasticsearch;

namespace Catalogo.AppService.Jogos.Services
{
    public class JogoAppService : IJogoAppService
    {
        private readonly IJogoRepository _jogoRepository;
        private readonly BaseLogger<JogoAppService> _logger;
        private readonly ElasticsearchClient _elasticsearch;

        private const string IndexName = "jogos";

        public JogoAppService(IJogoRepository jogoRepository, BaseLogger<JogoAppService> logger, ElasticsearchClient elasticsearch)
        {
            _jogoRepository = jogoRepository;
            _logger = logger;
            _elasticsearch = elasticsearch;
        }

        public JogoResponse BuscarJogo(Guid id)
        {
            try
            {
                Jogo? retorno = _jogoRepository.ObterPorId(id);

                if (retorno == null)
                    throw new Exception("Jogo inexistente");

                return ConverterParaResponse(retorno);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Erro ao buscar jogo: {ex.Message}");
                throw new Exception("Erro ao buscar jogo!", ex);
            }
        }

        public async Task CadastrarJogo(JogoRequest request)
        {
            try
            {
                Jogo jogo = new(
                    request.Nome,
                    request.Descricao,
                    request.Preco
                );

              
                _jogoRepository.Cadastrar(jogo);

                var documento = ConverterParaDocumento(jogo);

          
                var resultado = await _elasticsearch.IndexAsync(
                    documento,
                    descriptor => descriptor
                        .Index(IndexName)
                        .Id(documento.Id.ToString())
                );

                if (!resultado.IsValidResponse)
                {
                    _logger.LogError(
                        $"Erro ao indexar jogo {jogo.Id}: {resultado.DebugInformation}"
                    );

                    throw new Exception(
                        "O jogo foi salvo, mas não foi possível indexá-lo no Elasticsearch."
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Erro ao cadastrar jogo: {ex.Message}");
                throw new Exception("Erro ao cadastrar jogo!", ex);
            }
        }

        public async Task<IList<JogoResponse>> ListarJogos()
        {
            try
            {
                IList<Jogo> retorno =  _jogoRepository.ObterDados();

                return retorno
                    .Select(ConverterParaResponse)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Erro ao buscar jogos: {ex.Message}");
                throw new Exception("Erro ao buscar jogos!", ex);
            }
        }

        public async Task<IList<JogoResponse>> PesquisarJogos(string termo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(termo))
                    throw new ArgumentException("O termo de pesquisa é obrigatório.");

                var resultado = await _elasticsearch.SearchAsync<JogoIndexDocument>(
                    search => search
                        .Index(IndexName)
                        .Query(query => query
                            .MultiMatch(match => match
                                .Query(termo)
                                .Fields(new[] { "nome^3", "descricao" })
                                .Fuzziness(new Fuzziness("AUTO"))
                            )
                        )
                );

                if (!resultado.IsValidResponse)
                {
                    _logger.LogError(
                        $"Erro na pesquisa Elasticsearch: {resultado.DebugInformation}"
                    );

                    throw new Exception("Falha ao realizar pesquisa no Elasticsearch.");
                }

                return resultado.Documents
                    .Select(documento => new JogoResponse
                    {
                        Id = documento.Id,
                        Nome = documento.Nome,
                        Descricao = documento.Descricao,
                        Preco = documento.Preco
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Erro ao pesquisar jogos: {ex.Message}");
                throw new Exception("Erro ao pesquisar jogos!", ex);
            }
        }

        private static JogoResponse ConverterParaResponse(Jogo jogo)
        {
            return new JogoResponse
            {
                Id = jogo.Id,
                Nome = jogo.Nome,
                Descricao = jogo.Descricao,
                Preco = jogo.Preco
            };
        }

        public async Task EditarJogo(Guid id, JogoRequest request)
        {
            try
            {
                var jogo = _jogoRepository.ObterPorId(id);

                if (jogo == null)
                    throw new Exception("Jogo inexistente.");

                jogo.Nome = request.Nome;
                jogo.Descricao = request.Descricao;
                jogo.Preco = request.Preco;

                // Atualiza o MongoDB
                _jogoRepository.Alterar(jogo);

                // Atualiza o documento no Elasticsearch
                var documento = ConverterParaDocumento(jogo);

                var resultado = await _elasticsearch.IndexAsync(
                    documento,
                    descriptor => descriptor
                        .Index(IndexName)
                        .Id(documento.Id.ToString())
                );

                if (!resultado.IsValidResponse)
                {
                    _logger.LogError(
                        $"Erro ao atualizar índice do jogo {id}: {resultado.DebugInformation}"
                    );

                    throw new Exception("Não foi possível atualizar o índice do Elasticsearch.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Erro ao editar jogo: {ex.Message}");
                throw new Exception("Erro ao editar jogo!", ex);
            }
        }

        private static JogoIndexDocument ConverterParaDocumento(Jogo jogo)
        {
            return new JogoIndexDocument
            {
                Id = jogo.Id,
                Nome = jogo.Nome,
                Descricao = jogo.Descricao,
                Preco = jogo.Preco
            };
        }
    }
}