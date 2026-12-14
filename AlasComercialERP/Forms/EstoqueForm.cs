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
    public partial class EstoqueForm : Form
    {
        private const string ColunaSituacao = "Situacao";

        private readonly ProdutoDAO produtoDao = new ProdutoDAO();
        private readonly BindingSource produtosBindingSource = new BindingSource();
        private List<Produto> produtos = new List<Produto>();
        private bool sincronizando;
        private Label statusLabel;
        private Label previsaoLabel;
        private Label vazioLabel;

        public EstoqueForm()
        {
            InitializeComponent();
            ConfigurarTela();
            LoadTheme();
            ListarProdutos();
        }

        private void ConfigurarTela()
        {
            dgvProdutos.AutoGenerateColumns = true;
            dgvProdutos.DataSource = produtosBindingSource;
            dgvProdutos.SelectionChanged += DgvProdutos_SelectionChanged;
            dgvProdutos.CellFormatting += DgvProdutos_CellFormatting;
            cboProduto.SelectedIndexChanged += CboProduto_SelectedIndexChanged;

            btnEntrada.Click += BtnEntrada_Click;
            btnSaida.Click += BtnSaida_Click;
            btnListar.Click += BtnListar_Click;
            btnFechar.Click += BtnFechar_Click;

            // Quantidade minima 1: uma movimentacao de zero unidades nao faz sentido.
            numQuantidade.Minimum = 1;
            numQuantidade.Value = 1;

            previsaoLabel = new Label
            {
                AutoSize = false,
                Location = new Point(lblEstoqueAtual.Left, lblEstoqueAtualValor.Bottom + 6),
                Size = new Size(formPanel.ClientSize.Width - lblEstoqueAtual.Left - formPanel.Padding.Right, 60),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = UiTema.BodyFont(9.5F),
                ForeColor = UiTema.MutedText,
                TextAlign = ContentAlignment.TopLeft
            };
            formPanel.Controls.Add(previsaoLabel);
            numQuantidade.ValueChanged += (s, e) => AtualizarEstoqueAtual();

            statusLabel = UiTema.CriarLabelStatus(actionPanel, btnListar, btnFechar);
            vazioLabel = UiTema.CriarEstadoVazio(dgvProdutos);

            UiTema.DefinirDica(btnEntrada, "Somar a quantidade ao saldo do produto");
            UiTema.DefinirDica(btnSaida, "Subtrair a quantidade do saldo do produto");
            UiTema.DefinirDica(btnListar, "Recarregar os saldos (F5)");
            UiTema.DefinirDica(btnFechar, "Fechar o módulo (Esc)");

            UiTema.ConfigurarAtalhos(this, new Dictionary<Keys, Action>
            {
                { Keys.F5, () => UiTema.Clicar(btnListar) },
                { Keys.Control | Keys.F, () => cboProduto.Focus() },
                { Keys.Escape, () => UiTema.Clicar(btnFechar) }
            });
        }

        private async void ListarProdutos()
        {
            await ListarProdutosAsync(ObterIdSelecionado());
        }

        private async Task ListarProdutosAsync(int idParaSelecionar)
        {
            try
            {
                UseWaitCursor = true;
                var lista = await Task.Run(() => produtoDao.Listar());

                if (IsDisposed)
                    return;

                produtos = lista;
                sincronizando = true;
                try
                {
                    produtosBindingSource.DataSource = produtos;
                    CarregarCombo();
                    FormatarGrade();
                    dgvProdutos.ClearSelection();
                }
                finally
                {
                    sincronizando = false;
                }

                lblProdutos.Text = "Saldos de produtos (" + produtos.Count + ")";
                UiTema.AtualizarEstadoVazio(vazioLabel, dgvProdutos,
                    "Nenhum produto cadastrado.\nCadastre produtos no módulo Produtos para movimentar o estoque.");

                // Reseleciona somente depois que a lista e o combo foram recarregados.
                SelecionarProduto(idParaSelecionar);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível carregar os saldos de estoque.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private void CarregarCombo()
        {
            var lista = new List<Produto>
            {
                new Produto { IdProduto = 0, Nome = "Selecione um produto" }
            };
            lista.AddRange(produtos.OrderBy(p => p.Nome));

            cboProduto.DataSource = lista;
            cboProduto.DisplayMember = "Nome";
            cboProduto.ValueMember = "IdProduto";
        }

        private void FormatarGrade()
        {
            if (dgvProdutos.Columns.Count == 0)
                return;

            UiTema.ConfigurarColuna(dgvProdutos, "IdProduto", "Código", 40, alinharDireita: true);
            UiTema.ConfigurarColuna(dgvProdutos, "Nome", "Produto", 180);
            UiTema.ConfigurarColuna(dgvProdutos, "Estoque", "Saldo", 60, "N0", true);
            UiTema.ConfigurarColuna(dgvProdutos, "Descricao", "Descrição", 100, visivel: false);
            UiTema.ConfigurarColuna(dgvProdutos, "PrecoCusto", "Custo", 80, visivel: false);
            UiTema.ConfigurarColuna(dgvProdutos, "PrecoVenda", "Venda", 80, visivel: false);
            UiTema.ConfigurarColuna(dgvProdutos, "IdFornecedor", "Fornecedor", 100, visivel: false);

            if (!dgvProdutos.Columns.Contains(ColunaSituacao))
            {
                dgvProdutos.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = ColunaSituacao,
                    HeaderText = "Situação",
                    FillWeight = 90,
                    ReadOnly = true
                });
            }

            dgvProdutos.Columns[ColunaSituacao].DisplayIndex = dgvProdutos.Columns.Count - 1;
        }

        private void DgvProdutos_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !(dgvProdutos.Rows[e.RowIndex].DataBoundItem is Produto produto))
                return;

            bool baixo = produto.Estoque <= UiTema.LimiteEstoqueBaixo;
            string coluna = dgvProdutos.Columns[e.ColumnIndex].Name;

            if (coluna == ColunaSituacao)
            {
                e.Value = produto.Estoque == 0 ? "Sem estoque" : (baixo ? "Estoque baixo" : "Normal");
                e.FormattingApplied = true;
            }

            if (baixo && (coluna == ColunaSituacao || coluna == "Estoque"))
            {
                e.CellStyle.ForeColor = produto.Estoque == 0 ? UiTema.Danger : UiTema.Warning;
                e.CellStyle.Font = UiTema.TitleFont(9.5F);
            }
        }

        private void BtnEntrada_Click(object sender, EventArgs e)
        {
            MovimentarEstoque(true);
        }

        private void BtnSaida_Click(object sender, EventArgs e)
        {
            MovimentarEstoque(false);
        }

        private async void MovimentarEstoque(bool entrada)
        {
            Produto produto = ObterProdutoSelecionado();
            if (produto == null)
            {
                UiTema.MostrarStatus(statusLabel, "Selecione um produto para movimentar.", TipoStatus.Aviso);
                cboProduto.Focus();
                return;
            }

            int quantidade = Convert.ToInt32(numQuantidade.Value);

            if (!entrada && quantidade > produto.Estoque)
            {
                UiTema.MostrarStatus(statusLabel,
                    "A saída de " + quantidade + " un. é maior que o saldo atual (" + produto.Estoque + " un.).",
                    TipoStatus.Aviso);
                numQuantidade.Focus();
                return;
            }

            int saldoAnterior = produto.Estoque;

            try
            {
                UseWaitCursor = true;
                btnEntrada.Enabled = false;
                btnSaida.Enabled = false;

                if (entrada)
                    await Task.Run(() => produtoDao.AdicionarEstoque(produto.IdProduto, quantidade));
                else
                    await Task.Run(() => produtoDao.BaixarEstoque(produto.IdProduto, quantidade));

                if (IsDisposed)
                    return;

                numQuantidade.Value = 1;
                await ListarProdutosAsync(produto.IdProduto);

                Produto atualizado = ObterProdutoSelecionado();
                int saldoAtual = atualizado != null ? atualizado.Estoque : saldoAnterior + (entrada ? quantidade : -quantidade);
                UiTema.MostrarStatus(statusLabel,
                    (entrada ? "Entrada" : "Saída") + " de " + quantidade + " un. em \"" + produto.Nome +
                    "\" registrada. Saldo: " + saldoAnterior + " → " + saldoAtual + " un.",
                    TipoStatus.Sucesso);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível registrar a movimentação de estoque.", ex);
            }
            finally
            {
                if (!IsDisposed)
                {
                    UseWaitCursor = false;
                    AtualizarEstoqueAtual();
                }
            }
        }

        private void BtnListar_Click(object sender, EventArgs e)
        {
            ListarProdutos();
        }

        private void BtnFechar_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void CboProduto_SelectedIndexChanged(object sender, EventArgs e)
        {
            AtualizarEstoqueAtual();

            if (sincronizando)
                return;

            SelecionarLinhaDaGrade(ObterIdSelecionado());
        }

        private void DgvProdutos_SelectionChanged(object sender, EventArgs e)
        {
            if (sincronizando)
                return;

            if (dgvProdutos.CurrentRow?.DataBoundItem is Produto produto)
                SelecionarProduto(produto.IdProduto);
        }

        private Produto ObterProdutoSelecionado()
        {
            int id = ObterIdSelecionado();
            return produtos.FirstOrDefault(p => p.IdProduto == id);
        }

        private int ObterIdSelecionado()
        {
            if (cboProduto.SelectedValue == null)
                return 0;

            int id;
            return int.TryParse(cboProduto.SelectedValue.ToString(), out id) ? id : 0;
        }

        private void SelecionarProduto(int idProduto)
        {
            if (cboProduto.DataSource == null)
                return;

            sincronizando = true;
            try
            {
                cboProduto.SelectedValue = produtos.Any(p => p.IdProduto == idProduto) ? idProduto : 0;
                SelecionarLinhaDaGrade(ObterIdSelecionado());
            }
            finally
            {
                sincronizando = false;
            }

            AtualizarEstoqueAtual();
        }

        private void SelecionarLinhaDaGrade(int idProduto)
        {
            bool anterior = sincronizando;
            sincronizando = true;
            try
            {
                foreach (DataGridViewRow row in dgvProdutos.Rows)
                {
                    if (row.DataBoundItem is Produto produto && produto.IdProduto == idProduto)
                    {
                        dgvProdutos.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                        row.Selected = true;
                        return;
                    }
                }

                dgvProdutos.ClearSelection();
            }
            finally
            {
                sincronizando = anterior;
            }
        }

        private void AtualizarEstoqueAtual()
        {
            Produto produto = ObterProdutoSelecionado();
            int quantidade = Convert.ToInt32(numQuantidade.Value);

            if (produto == null)
            {
                lblEstoqueAtualValor.Text = "—";
                lblEstoqueAtualValor.ForeColor = UiTema.MutedText;
                previsaoLabel.Text = "Selecione um produto no campo acima ou na lista ao lado.";
                previsaoLabel.ForeColor = UiTema.MutedText;
                btnEntrada.Enabled = false;
                btnSaida.Enabled = false;
                return;
            }

            bool baixo = produto.Estoque <= UiTema.LimiteEstoqueBaixo;
            lblEstoqueAtualValor.Text = produto.Estoque + " un.";
            lblEstoqueAtualValor.ForeColor = produto.Estoque == 0 ? UiTema.Danger : (baixo ? UiTema.Warning : UiTema.Text);

            bool saidaPossivel = quantidade <= produto.Estoque;
            btnEntrada.Enabled = !UseWaitCursor;
            btnSaida.Enabled = saidaPossivel && !UseWaitCursor;

            string previsao = "Após entrada de " + quantidade + ": " + (produto.Estoque + quantidade) + " un.";
            previsao += saidaPossivel
                ? "\nApós saída de " + quantidade + ": " + (produto.Estoque - quantidade) + " un."
                : "\nSaída indisponível: quantidade maior que o saldo.";
            if (baixo)
                previsao += saidaPossivel ? "\nEstoque baixo (até " + UiTema.LimiteEstoqueBaixo + " un.)." : string.Empty;

            previsaoLabel.Text = previsao;
            previsaoLabel.ForeColor = saidaPossivel ? UiTema.MutedText : UiTema.Warning;
        }

        private void LoadTheme()
        {
            BackColor = UiTema.Background;
            UiTema.ApplyHeader(headerPanel, lblTitulo, lblSubtitulo);
            UiTema.ApplySurface(formPanel, gridPanel, actionPanel);
            UiTema.ApplyFormControls(formPanel);
            UiTema.ApplyButtons(actionPanel);
            UiTema.ApplySecondaryButton(btnListar);
            UiTema.ApplySecondaryButton(btnFechar);
            UiTema.ApplySectionTitle(lblProdutos);
            UiTema.ApplySectionTitle(lblMovimentacao);
            UiTema.ApplyGrid(dgvProdutos);
            dgvProdutos.ScrollBars = ScrollBars.Vertical;
            previsaoLabel.Font = UiTema.BodyFont(9.5F);
            lblEstoqueAtualValor.Font = UiTema.TitleFont(24F);
            AtualizarEstoqueAtual();
        }
    }
}
