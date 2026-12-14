using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlasComercialERP.DAO;

namespace AlasComercialERP.Forms
{
    public partial class RelatoriosForm : Form
    {
        private const string ConsultaProdutos = "Produtos";
        private const string ConsultaClientes = "Clientes";
        private const string ConsultaFornecedores = "Fornecedores";
        private const string ConsultaVendas = "Vendas";
        private const string ConsultaEstoqueBaixo = "Estoque baixo";

        private static readonly Dictionary<string, string> TitulosColunas = new Dictionary<string, string>
        {
            { "Codigo", "Código" },
            { "Descricao", "Descrição" },
            { "Endereco", "Endereço" },
            { "Email", "E-mail" },
            { "Situacao", "Situação" }
        };

        private readonly ProdutoDAO produtoDao = new ProdutoDAO();
        private readonly ClienteDAO clienteDao = new ClienteDAO();
        private readonly FornecedorDAO fornecedorDao = new FornecedorDAO();
        private readonly VendaDAO vendaDao = new VendaDAO();
        private readonly BindingSource relatorioBindingSource = new BindingSource();
        private Label contagemLabel;
        private Label vazioLabel;
        private int carregamentoAtual;

        public RelatoriosForm()
        {
            InitializeComponent();
            ConfigurarTela();
            LoadTheme();
            CarregarResumo();
            CarregarRelatorio();
        }

        private void ConfigurarTela()
        {
            dgvRelatorio.DataSource = relatorioBindingSource;
            cboRelatorio.Items.AddRange(new object[]
            {
                ConsultaProdutos,
                ConsultaClientes,
                ConsultaFornecedores,
                ConsultaVendas,
                ConsultaEstoqueBaixo
            });
            cboRelatorio.SelectedIndex = 0;
            cboRelatorio.SelectedIndexChanged += CboRelatorio_SelectedIndexChanged;
            btnAtualizar.Click += BtnAtualizar_Click;
            btnFechar.Click += BtnFechar_Click;

            lblCardVendas.Text = "Total em vendas";
            lblCardEstoqueBaixo.Text = "Estoque baixo (até " + UiTema.LimiteEstoqueBaixo + " un.)";

            ConfigurarCard(cardProdutos, ConsultaProdutos);
            ConfigurarCard(cardClientes, ConsultaClientes);
            ConfigurarCard(cardVendas, ConsultaVendas);
            ConfigurarCard(cardEstoqueBaixo, ConsultaEstoqueBaixo);

            contagemLabel = UiTema.CriarLabelStatus(filterPanel, btnAtualizar, btnFechar);
            vazioLabel = UiTema.CriarEstadoVazio(dgvRelatorio);

            UiTema.DefinirDica(btnAtualizar, "Recarregar indicadores e consulta (F5)");
            UiTema.DefinirDica(btnFechar, "Fechar o módulo (Esc)");
            UiTema.DefinirDica(cboRelatorio, "Escolha a consulta exibida na lista");

            UiTema.ConfigurarAtalhos(this, new Dictionary<Keys, Action>
            {
                { Keys.F5, () => UiTema.Clicar(btnAtualizar) },
                { Keys.Escape, () => UiTema.Clicar(btnFechar) }
            });
        }

        /// <summary>Cada card de indicador abre a consulta correspondente na lista abaixo.</summary>
        private void ConfigurarCard(Panel card, string consulta)
        {
            EventHandler abrir = (s, e) => cboRelatorio.SelectedItem = consulta;
            EventHandler realcar = (s, e) => card.BackColor = UiTema.PrimaryTint;
            EventHandler normal = (s, e) =>
            {
                if (!card.ClientRectangle.Contains(card.PointToClient(Cursor.Position)))
                    card.BackColor = UiTema.Surface;
            };

            var partes = new List<Control> { card };
            partes.AddRange(card.Controls.Cast<Control>());

            foreach (Control parte in partes)
            {
                parte.Cursor = Cursors.Hand;
                parte.Click += abrir;
                parte.MouseEnter += realcar;
                parte.MouseLeave += normal;
                UiTema.DefinirDica(parte, "Ver a consulta de " + consulta.ToLower());
            }
        }

        private async void CarregarResumo()
        {
            try
            {
                UseWaitCursor = true;
                var resumo = await Task.Run(() =>
                {
                    var produtos = produtoDao.Listar();
                    var clientes = clienteDao.Listar();
                    var vendas = vendaDao.Listar();

                    return new
                    {
                        TotalProdutos = produtos.Count,
                        TotalClientes = clientes.Count,
                        TotalVendas = vendas.Sum(v => v.ValorTotal),
                        EstoqueBaixo = produtos.Count(p => p.Estoque <= UiTema.LimiteEstoqueBaixo)
                    };
                });

                if (IsDisposed)
                    return;

                lblTotalProdutos.Text = resumo.TotalProdutos.ToString();
                lblTotalClientes.Text = resumo.TotalClientes.ToString();
                lblTotalVendas.Text = resumo.TotalVendas.ToString("C2");
                lblTotalEstoqueBaixo.Text = resumo.EstoqueBaixo.ToString();
                lblTotalEstoqueBaixo.ForeColor = resumo.EstoqueBaixo > 0 ? UiTema.Warning : UiTema.Success;
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível carregar os indicadores.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private async void CarregarRelatorio()
        {
            string consulta = cboRelatorio.Text;
            int carregamento = ++carregamentoAtual;

            try
            {
                UseWaitCursor = true;
                IList dados = await Task.Run(() => ConsultarDados(consulta));

                // Ignora respostas antigas se o usuario trocou de consulta no meio do carregamento.
                if (IsDisposed || carregamento != carregamentoAtual)
                    return;

                relatorioBindingSource.DataSource = dados;
                FormatarGrade();
                dgvRelatorio.ClearSelection();

                contagemLabel.ForeColor = UiTema.MutedText;
                contagemLabel.Text = UiTema.Plural(dados.Count, "registro", "registros") + " em " + consulta.ToLower();
                UiTema.AtualizarEstadoVazio(vazioLabel, dgvRelatorio, consulta == ConsultaEstoqueBaixo
                    ? "Nenhum produto com estoque baixo. Todos os saldos estão acima de " + UiTema.LimiteEstoqueBaixo + " unidades."
                    : "Nenhum registro encontrado em " + consulta.ToLower() + ".");
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível carregar a consulta de " + consulta.ToLower() + ".", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private IList ConsultarDados(string consulta)
        {
            switch (consulta)
            {
                case ConsultaClientes:
                    return clienteDao.Listar()
                        .Select(c => new
                        {
                            Codigo = c.IdCliente,
                            Cliente = c.Nome,
                            Documento = c.CPF_CNPJ,
                            c.Telefone,
                            c.Email,
                            c.Endereco
                        })
                        .ToList();

                case ConsultaFornecedores:
                    return fornecedorDao.Listar()
                        .Select(f => new
                        {
                            Codigo = f.IdFornecedor,
                            Fornecedor = f.Nome,
                            f.CNPJ,
                            f.Telefone,
                            f.Email
                        })
                        .ToList();

                case ConsultaVendas:
                    var nomesClientes = clienteDao.Listar()
                        .GroupBy(c => c.IdCliente)
                        .ToDictionary(g => g.Key, g => g.First().Nome);

                    return vendaDao.Listar()
                        .OrderByDescending(v => v.DataVenda)
                        .Select(v => new
                        {
                            Codigo = v.IdVenda,
                            Data = v.DataVenda,
                            Cliente = nomesClientes.ContainsKey(v.IdCliente) ? nomesClientes[v.IdCliente] : "Cliente #" + v.IdCliente,
                            Status = v.StatusVenda,
                            Total = v.ValorTotal
                        })
                        .ToList();

                case ConsultaEstoqueBaixo:
                    return produtoDao.Listar()
                        .Where(p => p.Estoque <= UiTema.LimiteEstoqueBaixo)
                        .OrderBy(p => p.Estoque)
                        .Select(p => new
                        {
                            Codigo = p.IdProduto,
                            Produto = p.Nome,
                            p.Estoque,
                            Situacao = p.Estoque == 0 ? "Sem estoque" : "Estoque baixo",
                            Custo = p.PrecoCusto,
                            Venda = p.PrecoVenda
                        })
                        .ToList();

                default:
                    var nomesFornecedores = fornecedorDao.Listar()
                        .GroupBy(f => f.IdFornecedor)
                        .ToDictionary(g => g.Key, g => g.First().Nome);

                    return produtoDao.Listar()
                        .Select(p => new
                        {
                            Codigo = p.IdProduto,
                            Produto = p.Nome,
                            Descricao = p.Descricao,
                            Custo = p.PrecoCusto,
                            Venda = p.PrecoVenda,
                            p.Estoque,
                            Fornecedor = p.IdFornecedor.HasValue && nomesFornecedores.ContainsKey(p.IdFornecedor.Value)
                                ? nomesFornecedores[p.IdFornecedor.Value]
                                : "Sem fornecedor"
                        })
                        .ToList();
            }
        }

        private void FormatarGrade()
        {
            foreach (DataGridViewColumn column in dgvRelatorio.Columns)
            {
                string titulo;
                if (TitulosColunas.TryGetValue(column.Name, out titulo))
                    column.HeaderText = titulo;

                bool numerica = column.ValueType == typeof(decimal) || column.ValueType == typeof(int);
                if (column.ValueType == typeof(decimal))
                    column.DefaultCellStyle.Format = "C2";

                if (column.Name == "Data")
                    column.DefaultCellStyle.Format = "dd/MM/yyyy";

                if (numerica)
                {
                    column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                column.FillWeight = column.Name == "Codigo" ? 45 : (numerica ? 70 : 120);
                column.MinimumWidth = 48;
            }
        }

        private void CboRelatorio_SelectedIndexChanged(object sender, EventArgs e)
        {
            CarregarRelatorio();
        }

        private void BtnAtualizar_Click(object sender, EventArgs e)
        {
            CarregarResumo();
            CarregarRelatorio();
        }

        private void BtnFechar_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void LoadTheme()
        {
            BackColor = UiTema.Background;
            UiTema.ApplyHeader(headerPanel, lblTitulo, lblSubtitulo);
            UiTema.ApplySurface(filterPanel, gridPanel);
            UiTema.ApplyFormControls(filterPanel);
            UiTema.ApplyButtons(filterPanel);
            UiTema.ApplySecondaryButton(btnFechar);
            UiTema.ApplySectionTitle(lblRelatorio);
            UiTema.ApplySummaryCards(summaryPanel);
            UiTema.ApplyGrid(dgvRelatorio);
        }
    }
}
