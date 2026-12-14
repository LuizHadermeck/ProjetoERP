using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlasComercialERP.DAO;
using AlasComercialERP.Mapeamento;

namespace AlasComercialERP.Forms
{
    public partial class ProdutosForm : Form
    {
        private readonly ProdutoDAO produtoDao = new ProdutoDAO();
        private readonly FornecedorDAO fornecedorDao = new FornecedorDAO();
        private readonly BindingSource produtosBindingSource = new BindingSource();
        private List<Produto> todosProdutos = new List<Produto>();
        private Dictionary<int, string> nomesFornecedores = new Dictionary<int, string>();
        private int? produtoSelecionadoId;
        private bool limpandoFormulario;
        private Label statusLabel;
        private Label vazioLabel;
        private Label margemLabel;
        private TextBox buscaTextBox;
        private ErrorProvider erros;

        public ProdutosForm()
        {
            InitializeComponent();
            ConfigurarTela();
            LoadTheme();
            CarregarFornecedores();
            ListarProdutos();
        }

        private void ConfigurarTela()
        {
            dgvProdutos.AutoGenerateColumns = true;
            dgvProdutos.DataSource = produtosBindingSource;
            dgvProdutos.SelectionChanged += DgvProdutos_SelectionChanged;
            dgvProdutos.CellDoubleClick += DgvProdutos_CellDoubleClick;
            dgvProdutos.CellFormatting += DgvProdutos_CellFormatting;

            btnNovo.Click += BtnNovo_Click;
            btnSalvar.Click += BtnSalvar_Click;
            btnAlterar.Click += BtnAlterar_Click;
            btnExcluir.Click += BtnExcluir_Click;
            btnListar.Click += BtnListar_Click;
            btnFechar.Click += BtnFechar_Click;

            numPrecoCusto.Minimum = 0;
            numPrecoVenda.Minimum = 0;
            numEstoque.Minimum = 0;
            numPrecoCusto.ValueChanged += (s, e) => AtualizarMargem();
            numPrecoVenda.ValueChanged += (s, e) => AtualizarMargem();

            lblNome.Text = "Nome *";
            erros = UiValidacao.CriarErrorProvider(this);
            statusLabel = UiTema.CriarLabelStatus(actionPanel, btnListar, btnFechar);
            vazioLabel = UiTema.CriarEstadoVazio(dgvProdutos);
            buscaTextBox = UiTema.CriarCampoBusca(gridPanel, lblListaProdutos, "Nome, descrição ou fornecedor");
            buscaTextBox.TextChanged += (s, e) => AplicarFiltro();

            margemLabel = new Label
            {
                AutoSize = false,
                Size = new Size(190, lblPrecoVenda.Height),
                Location = new Point(numPrecoVenda.Right - 190, lblPrecoVenda.Top),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Font = UiTema.TitleFont(9F)
            };
            formPanel.Controls.Add(margemLabel);

            UiTema.DefinirDica(btnNovo, "Limpar o formulário para um novo produto (Ctrl+N)");
            UiTema.DefinirDica(btnSalvar, "Cadastrar o novo produto (Ctrl+S)");
            UiTema.DefinirDica(btnAlterar, "Salvar as alterações do produto selecionado (Ctrl+S)");
            UiTema.DefinirDica(btnExcluir, "Excluir o produto selecionado");
            UiTema.DefinirDica(btnListar, "Recarregar a lista (F5)");
            UiTema.DefinirDica(btnFechar, "Fechar o módulo (Esc)");

            UiTema.ConfigurarAtalhos(this, new Dictionary<Keys, Action>
            {
                { Keys.Control | Keys.N, () => UiTema.Clicar(btnNovo) },
                { Keys.Control | Keys.S, () => UiTema.Clicar(produtoSelecionadoId.HasValue ? btnAlterar : btnSalvar) },
                { Keys.F5, () => UiTema.Clicar(btnListar) },
                { Keys.Control | Keys.F, () => buscaTextBox.Focus() },
                { Keys.Escape, CancelarOuFechar }
            });

            AtualizarModo();
        }

        private async void CarregarFornecedores()
        {
            var fornecedores = new List<Fornecedor>
            {
                new Fornecedor { IdFornecedor = 0, Nome = "Sem fornecedor" }
            };

            try
            {
                UseWaitCursor = true;
                fornecedores.AddRange(await Task.Run(() => fornecedorDao.Listar()));
            }
            catch (Exception)
            {
                UiTema.MostrarStatus(statusLabel,
                    "Fornecedores indisponíveis no momento. Você ainda pode cadastrar produtos sem fornecedor.",
                    TipoStatus.Aviso);
            }
            finally
            {
                UseWaitCursor = false;
            }

            if (IsDisposed)
                return;

            nomesFornecedores = fornecedores
                .Where(f => f.IdFornecedor > 0)
                .GroupBy(f => f.IdFornecedor)
                .ToDictionary(g => g.Key, g => g.First().Nome);

            int? selecionado = ObterFornecedorSelecionado();
            cboFornecedor.DataSource = fornecedores;
            cboFornecedor.DisplayMember = "Nome";
            cboFornecedor.ValueMember = "IdFornecedor";
            SelecionarFornecedor(selecionado);
            dgvProdutos.Invalidate();
        }

        private async void ListarProdutos()
        {
            await ListarProdutosAsync(null);
        }

        private async Task ListarProdutosAsync(int? manterSelecionadoId)
        {
            try
            {
                UseWaitCursor = true;
                var produtos = await Task.Run(() => produtoDao.Listar());

                if (IsDisposed)
                    return;

                todosProdutos = produtos;
                if (manterSelecionadoId.HasValue && produtos.Any(p => p.IdProduto == manterSelecionadoId.Value))
                {
                    AplicarFiltro();
                    SelecionarNaGrade(manterSelecionadoId.Value);
                }
                else
                {
                    LimparFormulario();
                    AplicarFiltro();
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível carregar os produtos.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private void AplicarFiltro()
        {
            string termo = buscaTextBox.Text.Trim();
            List<Produto> lista = string.IsNullOrEmpty(termo)
                ? todosProdutos
                : todosProdutos.Where(p =>
                        UiTema.ContemTexto(p.Nome, termo) ||
                        UiTema.ContemTexto(p.Descricao, termo) ||
                        UiTema.ContemTexto(NomeFornecedor(p.IdFornecedor), termo))
                    .ToList();

            limpandoFormulario = true;
            try
            {
                produtosBindingSource.DataSource = lista;
                FormatarGrade();
                dgvProdutos.ClearSelection();
                if (dgvProdutos.Rows.Count > 0)
                    dgvProdutos.CurrentCell = null;
            }
            finally
            {
                limpandoFormulario = false;
            }

            lblListaProdutos.Text = string.IsNullOrEmpty(termo)
                ? "Produtos cadastrados (" + todosProdutos.Count + ")"
                : "Produtos encontrados (" + lista.Count + " de " + todosProdutos.Count + ")";

            UiTema.AtualizarEstadoVazio(vazioLabel, dgvProdutos, string.IsNullOrEmpty(termo)
                ? "Nenhum produto cadastrado ainda.\nPreencha o formulário ao lado e clique em Salvar."
                : "Nenhum produto encontrado para \"" + termo + "\".");
        }

        private void FormatarGrade()
        {
            if (dgvProdutos.Columns.Count == 0)
                return;

            UiTema.ConfigurarColuna(dgvProdutos, "IdProduto", "Código", 40, alinharDireita: true);
            UiTema.ConfigurarColuna(dgvProdutos, "Nome", "Produto", 150);
            UiTema.ConfigurarColuna(dgvProdutos, "Descricao", "Descrição", 110);
            UiTema.ConfigurarColuna(dgvProdutos, "PrecoCusto", "Custo", 90, "C2", true);
            UiTema.ConfigurarColuna(dgvProdutos, "PrecoVenda", "Venda", 90, "C2", true);
            UiTema.ConfigurarColuna(dgvProdutos, "Estoque", "Estoque", 60, "N0", true);
            UiTema.ConfigurarColuna(dgvProdutos, "IdFornecedor", "Fornecedor", 110);
        }

        private void DgvProdutos_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            string coluna = dgvProdutos.Columns[e.ColumnIndex].Name;

            if (coluna == "IdFornecedor")
            {
                e.Value = NomeFornecedor(e.Value as int?);
                e.FormattingApplied = true;
            }
            else if (coluna == "Estoque" && e.Value is int estoque && estoque <= UiTema.LimiteEstoqueBaixo)
            {
                e.CellStyle.ForeColor = UiTema.Warning;
                e.CellStyle.Font = UiTema.TitleFont(9.5F);
            }
        }

        private string NomeFornecedor(int? idFornecedor)
        {
            if (!idFornecedor.HasValue || idFornecedor.Value <= 0)
                return "Sem fornecedor";

            string nome;
            return nomesFornecedores.TryGetValue(idFornecedor.Value, out nome) ? nome : "Fornecedor #" + idFornecedor.Value;
        }

        private void BtnNovo_Click(object sender, EventArgs e)
        {
            LimparFormulario();
            txtNome.Focus();
        }

        private async void BtnSalvar_Click(object sender, EventArgs e)
        {
            if (!TryCriarProduto(out Produto produto))
                return;

            try
            {
                UseWaitCursor = true;
                await Task.Run(() => produtoDao.Inserir(produto));
                if (IsDisposed)
                    return;

                await ListarProdutosAsync(null);
                UiTema.MostrarStatus(statusLabel, "Produto \"" + produto.Nome + "\" cadastrado. Formulário pronto para o próximo.", TipoStatus.Sucesso);
                txtNome.Focus();
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível salvar o produto.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private async void BtnAlterar_Click(object sender, EventArgs e)
        {
            if (!produtoSelecionadoId.HasValue)
            {
                UiTema.MostrarStatus(statusLabel, "Selecione um produto na lista para alterar.", TipoStatus.Aviso);
                return;
            }

            if (!TryCriarProduto(out Produto produto))
                return;

            produto.IdProduto = produtoSelecionadoId.Value;

            try
            {
                UseWaitCursor = true;
                await Task.Run(() => produtoDao.Alterar(produto));
                if (IsDisposed)
                    return;

                await ListarProdutosAsync(produto.IdProduto);
                UiTema.MostrarStatus(statusLabel, "Alterações do produto \"" + produto.Nome + "\" salvas.", TipoStatus.Sucesso);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível salvar as alterações do produto.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private async void BtnExcluir_Click(object sender, EventArgs e)
        {
            if (!produtoSelecionadoId.HasValue)
            {
                UiTema.MostrarStatus(statusLabel, "Selecione um produto na lista para excluir.", TipoStatus.Aviso);
                return;
            }

            string nome = txtNome.Text.Trim();
            var confirmacao = MessageBox.Show(
                "Excluir o produto \"" + nome + "\"?\n\nEsta ação não pode ser desfeita.",
                "Confirmar exclusão",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (confirmacao != DialogResult.Yes)
                return;

            int id = produtoSelecionadoId.Value;

            try
            {
                UseWaitCursor = true;
                await Task.Run(() => produtoDao.Excluir(id));
                if (IsDisposed)
                    return;

                await ListarProdutosAsync(null);
                UiTema.MostrarStatus(statusLabel, "Produto \"" + nome + "\" excluído.", TipoStatus.Sucesso);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível excluir o produto. Ele pode estar vinculado a vendas ou composições.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private void BtnListar_Click(object sender, EventArgs e)
        {
            CarregarFornecedores();
            ListarProdutos();
        }

        private void BtnFechar_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void CancelarOuFechar()
        {
            // Esc limpa a busca ou cancela a edicao em andamento; com o formulario vazio, fecha o modulo.
            if (buscaTextBox.Focused && buscaTextBox.TextLength > 0)
            {
                buscaTextBox.Clear();
                return;
            }

            if (produtoSelecionadoId.HasValue)
            {
                LimparFormulario();
                UiTema.MostrarStatus(statusLabel, "Edição cancelada.", TipoStatus.Info);
                return;
            }

            UiTema.Clicar(btnFechar);
        }

        private void DgvProdutos_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                PreencherFormularioSelecionado();
                txtNome.Focus();
            }
        }

        private void DgvProdutos_SelectionChanged(object sender, EventArgs e)
        {
            PreencherFormularioSelecionado();
        }

        private void PreencherFormularioSelecionado()
        {
            if (limpandoFormulario)
                return;

            if (!(dgvProdutos.CurrentRow?.DataBoundItem is Produto produto))
                return;

            erros.Clear();
            produtoSelecionadoId = produto.IdProduto;
            txtNome.Text = produto.Nome;
            txtDescricao.Text = produto.Descricao;
            numPrecoCusto.Value = AjustarValorNumerico(produto.PrecoCusto, numPrecoCusto);
            numPrecoVenda.Value = AjustarValorNumerico(produto.PrecoVenda, numPrecoVenda);
            numEstoque.Value = AjustarValorNumerico(produto.Estoque, numEstoque);
            SelecionarFornecedor(produto.IdFornecedor);
            AtualizarModo();
        }

        private void SelecionarNaGrade(int idProduto)
        {
            foreach (DataGridViewRow row in dgvProdutos.Rows)
            {
                if (row.DataBoundItem is Produto produto && produto.IdProduto == idProduto)
                {
                    dgvProdutos.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                    row.Selected = true;
                    PreencherFormularioSelecionado();
                    return;
                }
            }
        }

        private bool TryCriarProduto(out Produto produto)
        {
            produto = null;

            string nome = txtNome.Text.Trim();
            bool valido = UiValidacao.Aplicar(erros, new[]
            {
                new KeyValuePair<Control, string>(txtNome, string.IsNullOrWhiteSpace(nome) ? "Informe o nome do produto." : null)
            });

            if (!valido)
            {
                UiTema.MostrarStatus(statusLabel, "Corrija o campo destacado para continuar.", TipoStatus.Aviso);
                return false;
            }

            produto = new Produto
            {
                Nome = nome,
                Descricao = txtDescricao.Text.Trim(),
                PrecoCusto = numPrecoCusto.Value,
                PrecoVenda = numPrecoVenda.Value,
                Estoque = Convert.ToInt32(numEstoque.Value),
                IdFornecedor = ObterFornecedorSelecionado()
            };

            return true;
        }

        private void AtualizarMargem()
        {
            decimal custo = numPrecoCusto.Value;
            decimal venda = numPrecoVenda.Value;

            if (venda <= 0 || custo <= 0)
            {
                margemLabel.Text = string.Empty;
                return;
            }

            if (venda < custo)
            {
                margemLabel.Text = "Abaixo do custo";
                margemLabel.ForeColor = UiTema.Danger;
                return;
            }

            decimal margem = (venda - custo) / venda;
            margemLabel.Text = "Margem " + margem.ToString("P1");
            margemLabel.ForeColor = UiTema.Success;
        }

        private void AtualizarModo()
        {
            bool editando = produtoSelecionadoId.HasValue;
            btnSalvar.Enabled = !editando;
            btnAlterar.Enabled = editando;
            btnExcluir.Enabled = editando;
            lblDadosProduto.Text = editando
                ? "Editando produto #" + produtoSelecionadoId.Value
                : "Novo produto";
        }

        private int? ObterFornecedorSelecionado()
        {
            if (cboFornecedor.SelectedValue == null)
                return null;

            int idFornecedor;
            if (int.TryParse(cboFornecedor.SelectedValue.ToString(), out idFornecedor) && idFornecedor > 0)
                return idFornecedor;

            return null;
        }

        private void SelecionarFornecedor(int? idFornecedor)
        {
            if (cboFornecedor.DataSource == null)
                return;

            cboFornecedor.SelectedValue = idFornecedor.GetValueOrDefault(0);
        }

        private decimal AjustarValorNumerico(decimal valor, NumericUpDown controle)
        {
            if (valor < controle.Minimum)
                return controle.Minimum;

            if (valor > controle.Maximum)
                return controle.Maximum;

            return valor;
        }

        private void LimparFormulario()
        {
            limpandoFormulario = true;

            try
            {
                produtoSelecionadoId = null;
                erros.Clear();
                txtNome.Clear();
                txtDescricao.Clear();
                numPrecoCusto.Value = 0;
                numPrecoVenda.Value = 0;
                numEstoque.Value = 0;
                SelecionarFornecedor(null);
                dgvProdutos.ClearSelection();

                if (dgvProdutos.Rows.Count > 0)
                    dgvProdutos.CurrentCell = null;
            }
            finally
            {
                limpandoFormulario = false;
            }

            AtualizarModo();
        }

        private void LoadTheme()
        {
            BackColor = UiTema.Background;
            UiTema.ApplyHeader(headerPanel, lblTitulo, lblSubtitulo);
            UiTema.ApplySurface(formPanel, gridPanel, actionPanel);
            UiTema.ApplyFormControls(formPanel);
            UiTema.ApplyButtons(actionPanel);
            UiTema.ApplySecondaryButton(btnNovo);
            UiTema.ApplySecondaryButton(btnListar);
            UiTema.ApplySecondaryButton(btnFechar);
            UiTema.ApplyDangerButton(btnExcluir);
            UiTema.ApplySectionTitle(lblListaProdutos);
            UiTema.ApplySectionTitle(lblDadosProduto);
            UiTema.ApplyGrid(dgvProdutos);
        }

        private void dgvProdutos_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
