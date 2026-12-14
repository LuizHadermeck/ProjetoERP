using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlasComercialERP.DAO;
using AlasComercialERP.Mapeamento;
using System.Data.SqlClient;

namespace AlasComercialERP.Forms
{
    public partial class FornecedoresForm : Form
    {
        private readonly FornecedorDAO fornecedorDao = new FornecedorDAO();
        private readonly ProdutoDAO produtoDao = new ProdutoDAO();
        private readonly BindingSource fornecedoresBindingSource = new BindingSource();
        private List<Fornecedor> todosFornecedores = new List<Fornecedor>();
        private int? fornecedorSelecionadoId;
        private bool limpandoFormulario;
        private Label statusLabel;
        private Label vazioLabel;
        private TextBox buscaTextBox;
        private ErrorProvider erros;

        public FornecedoresForm()
        {
            InitializeComponent();
            ConfigurarTela();
            LoadTheme();
            ListarFornecedores();
        }

        private void ConfigurarTela()
        {
            dgvFornecedores.AutoGenerateColumns = true;
            dgvFornecedores.DataSource = fornecedoresBindingSource;
            dgvFornecedores.SelectionChanged += DgvFornecedores_SelectionChanged;
            dgvFornecedores.CellDoubleClick += DgvFornecedores_CellDoubleClick;

            btnNovo.Click += BtnNovo_Click;
            btnSalvar.Click += BtnSalvar_Click;
            btnAlterar.Click += BtnAlterar_Click;
            btnExcluir.Click += BtnExcluir_Click;
            btnListar.Click += BtnListar_Click;
            btnFechar.Click += BtnFechar_Click;

            lblNome.Text = "Nome *";
            UiValidacao.FormatarAoSair(txtCnpj, UiValidacao.FormatarCpfCnpj);
            UiValidacao.FormatarAoSair(txtTelefone, UiValidacao.FormatarTelefone);

            erros = UiValidacao.CriarErrorProvider(this);
            statusLabel = UiTema.CriarLabelStatus(actionPanel, btnListar, btnFechar);
            vazioLabel = UiTema.CriarEstadoVazio(dgvFornecedores);
            buscaTextBox = UiTema.CriarCampoBusca(gridPanel, lblListaFornecedores, "Nome, CNPJ, telefone ou e-mail");
            buscaTextBox.TextChanged += (s, e) => AplicarFiltro();

            UiTema.DefinirDica(txtCnpj, "Digite só os números: o CNPJ é formatado ao sair do campo.");
            UiTema.DefinirDica(txtTelefone, "Digite o DDD e o número: o telefone é formatado ao sair do campo.");
            UiTema.DefinirDica(btnNovo, "Limpar o formulário para um novo fornecedor (Ctrl+N)");
            UiTema.DefinirDica(btnSalvar, "Cadastrar o novo fornecedor (Ctrl+S)");
            UiTema.DefinirDica(btnAlterar, "Salvar as alterações do fornecedor selecionado (Ctrl+S)");
            UiTema.DefinirDica(btnExcluir, "Excluir o fornecedor selecionado");
            UiTema.DefinirDica(btnListar, "Recarregar a lista (F5)");
            UiTema.DefinirDica(btnFechar, "Fechar o módulo (Esc)");

            UiTema.ConfigurarAtalhos(this, new Dictionary<Keys, Action>
            {
                { Keys.Control | Keys.N, () => UiTema.Clicar(btnNovo) },
                { Keys.Control | Keys.S, () => UiTema.Clicar(fornecedorSelecionadoId.HasValue ? btnAlterar : btnSalvar) },
                { Keys.F5, () => UiTema.Clicar(btnListar) },
                { Keys.Control | Keys.F, () => buscaTextBox.Focus() },
                { Keys.Escape, CancelarOuFechar }
            });

            AtualizarModo();
        }

        private async void ListarFornecedores()
        {
            await ListarFornecedoresAsync(null);
        }

        private async Task ListarFornecedoresAsync(int? manterSelecionadoId)
        {
            try
            {
                UseWaitCursor = true;
                var fornecedores = await Task.Run(() => fornecedorDao.Listar());

                if (IsDisposed)
                    return;

                todosFornecedores = fornecedores;
                if (manterSelecionadoId.HasValue && fornecedores.Any(c => c.IdFornecedor == manterSelecionadoId.Value))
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
                    UiTema.MostrarErro(this, "Não foi possível carregar os fornecedores.", ex);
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
            string termoDigitos = UiValidacao.SomenteDigitos(termo);
            List<Fornecedor> lista = string.IsNullOrEmpty(termo)
                ? todosFornecedores
                : todosFornecedores.Where(c =>
                        UiTema.ContemTexto(c.Nome, termo) ||
                        UiTema.ContemTexto(c.Email, termo) ||
                        UiTema.ContemTexto(c.CNPJ, termo) ||
                        UiTema.ContemTexto(c.Telefone, termo) ||
                        (termoDigitos.Length >= 3 &&
                            (UiValidacao.SomenteDigitos(c.CNPJ).Contains(termoDigitos) ||
                             UiValidacao.SomenteDigitos(c.Telefone).Contains(termoDigitos))))
                    .ToList();

            limpandoFormulario = true;
            try
            {
                fornecedoresBindingSource.DataSource = lista;
                FormatarGrade();
                dgvFornecedores.ClearSelection();
                if (dgvFornecedores.Rows.Count > 0)
                    dgvFornecedores.CurrentCell = null;
            }
            finally
            {
                limpandoFormulario = false;
            }

            lblListaFornecedores.Text = string.IsNullOrEmpty(termo)
                ? "Fornecedores cadastrados (" + todosFornecedores.Count + ")"
                : "Fornecedores encontrados (" + lista.Count + " de " + todosFornecedores.Count + ")";

            UiTema.AtualizarEstadoVazio(vazioLabel, dgvFornecedores, string.IsNullOrEmpty(termo)
                ? "Nenhum fornecedor cadastrado ainda.\nPreencha o formulário ao lado e clique em Salvar."
                : "Nenhum fornecedor encontrado para \"" + termo + "\".");
        }

        private void FormatarGrade()
        {
            if (dgvFornecedores.Columns.Count == 0)
                return;

            UiTema.ConfigurarColuna(dgvFornecedores, "IdFornecedor", "Código", 40, alinharDireita: true);
            UiTema.ConfigurarColuna(dgvFornecedores, "Nome", "Fornecedor", 140);
            UiTema.ConfigurarColuna(dgvFornecedores, "CNPJ", "CNPJ", 120);
            UiTema.ConfigurarColuna(dgvFornecedores, "Telefone", "Telefone", 95);
            UiTema.ConfigurarColuna(dgvFornecedores, "Email", "E-mail", 130);
        }

        private void BtnNovo_Click(object sender, EventArgs e)
        {
            LimparFormulario();
            txtNome.Focus();
        }

        private async void BtnSalvar_Click(object sender, EventArgs e)
        {
            if (!TryCriarFornecedor(out Fornecedor fornecedor))
                return;

            try
            {
                UseWaitCursor = true;
                await Task.Run(() => fornecedorDao.Inserir(fornecedor));
                if (IsDisposed)
                    return;

                await ListarFornecedoresAsync(null);
                UiTema.MostrarStatus(statusLabel, "Fornecedor \"" + fornecedor.Nome + "\" cadastrado. Formulário pronto para o próximo.", TipoStatus.Sucesso);
                txtNome.Focus();
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível salvar o fornecedor.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private async void BtnAlterar_Click(object sender, EventArgs e)
        {
            if (!fornecedorSelecionadoId.HasValue)
            {
                UiTema.MostrarStatus(statusLabel, "Selecione um fornecedor na lista para alterar.", TipoStatus.Aviso);
                return;
            }

            if (!TryCriarFornecedor(out Fornecedor fornecedor))
                return;

            fornecedor.IdFornecedor = fornecedorSelecionadoId.Value;

            try
            {
                UseWaitCursor = true;
                await Task.Run(() => fornecedorDao.Alterar(fornecedor));
                if (IsDisposed)
                    return;

                await ListarFornecedoresAsync(fornecedor.IdFornecedor);
                UiTema.MostrarStatus(statusLabel, "Alterações do fornecedor \"" + fornecedor.Nome + "\" salvas.", TipoStatus.Sucesso);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível salvar as alterações do fornecedor.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private async void BtnExcluir_Click(object sender, EventArgs e)
        {
            if (!fornecedorSelecionadoId.HasValue)
            {
                UiTema.MostrarStatus(statusLabel, "Selecione um fornecedor na lista para excluir.", TipoStatus.Aviso);
                return;
            }

            string nome = txtNome.Text.Trim();
            var confirmacao = MessageBox.Show(
                "Excluir o fornecedor \"" + nome + "\"?\n\nEsta ação não pode ser desfeita.",
                "Confirmar exclusão",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (confirmacao != DialogResult.Yes)
                return;

            int id = fornecedorSelecionadoId.Value;

            try
            {
                UseWaitCursor = true;
                int totalProdutos = await Task.Run(() => produtoDao.ContarPorFornecedor(id));
                if (IsDisposed)
                    return;

                if (totalProdutos > 0)
                {
                    MessageBox.Show(
                        "Não é possível excluir \"" + nome + "\" porque ele está vinculado a " +
                        UiTema.Plural(totalProdutos, "produto", "produtos") + ".\n\n" +
                        "Altere esses produtos para outro fornecedor (ou \"Sem fornecedor\") e tente novamente.",
                        "Fornecedor em uso",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                await Task.Run(() => fornecedorDao.Excluir(id));
                if (IsDisposed)
                    return;

                await ListarFornecedoresAsync(null);
                UiTema.MostrarStatus(statusLabel, "Fornecedor \"" + nome + "\" excluído.", TipoStatus.Sucesso);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                MessageBox.Show(
                    "Não é possível excluir \"" + nome + "\" porque existem registros vinculados a ele.\n\n" +
                    "Verifique os produtos cadastrados e remova ou altere o fornecedor antes de tentar novamente.",
                    "Fornecedor em uso",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível excluir o fornecedor.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private void BtnListar_Click(object sender, EventArgs e)
        {
            ListarFornecedores();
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

            if (fornecedorSelecionadoId.HasValue)
            {
                LimparFormulario();
                UiTema.MostrarStatus(statusLabel, "Edição cancelada.", TipoStatus.Info);
                return;
            }

            UiTema.Clicar(btnFechar);
        }

        private void DgvFornecedores_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                PreencherFormularioSelecionado();
                txtNome.Focus();
            }
        }

        private void DgvFornecedores_SelectionChanged(object sender, EventArgs e)
        {
            PreencherFormularioSelecionado();
        }

        private void PreencherFormularioSelecionado()
        {
            if (limpandoFormulario)
                return;

            if (!(dgvFornecedores.CurrentRow?.DataBoundItem is Fornecedor fornecedor))
                return;

            erros.Clear();
            fornecedorSelecionadoId = fornecedor.IdFornecedor;
            txtNome.Text = fornecedor.Nome;
            txtCnpj.Text = fornecedor.CNPJ;
            txtTelefone.Text = fornecedor.Telefone;
            txtEmail.Text = fornecedor.Email;
            AtualizarModo();
        }

        private void SelecionarNaGrade(int idFornecedor)
        {
            foreach (DataGridViewRow row in dgvFornecedores.Rows)
            {
                if (row.DataBoundItem is Fornecedor fornecedor && fornecedor.IdFornecedor == idFornecedor)
                {
                    dgvFornecedores.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                    row.Selected = true;
                    PreencherFormularioSelecionado();
                    return;
                }
            }
        }

        private bool TryCriarFornecedor(out Fornecedor fornecedor)
        {
            fornecedor = null;

            txtCnpj.Text = UiValidacao.FormatarCpfCnpj(txtCnpj.Text);
            txtTelefone.Text = UiValidacao.FormatarTelefone(txtTelefone.Text);

            string nome = txtNome.Text.Trim();
            bool valido = UiValidacao.Aplicar(erros, new[]
            {
                new KeyValuePair<Control, string>(txtNome, string.IsNullOrWhiteSpace(nome) ? "Informe o nome do fornecedor." : null),
                new KeyValuePair<Control, string>(txtCnpj, UiValidacao.ValidarCpfCnpj(txtCnpj.Text, false)),
                new KeyValuePair<Control, string>(txtTelefone, UiValidacao.ValidarTelefone(txtTelefone.Text)),
                new KeyValuePair<Control, string>(txtEmail, UiValidacao.ValidarEmail(txtEmail.Text))
            });

            if (!valido)
            {
                UiTema.MostrarStatus(statusLabel, "Corrija os campos destacados para continuar.", TipoStatus.Aviso);
                return false;
            }

            fornecedor = new Fornecedor
            {
                Nome = nome,
                CNPJ = txtCnpj.Text.Trim(),
                Telefone = txtTelefone.Text.Trim(),
                Email = txtEmail.Text.Trim(),
            };

            return true;
        }

        private void AtualizarModo()
        {
            bool editando = fornecedorSelecionadoId.HasValue;
            btnSalvar.Enabled = !editando;
            btnAlterar.Enabled = editando;
            btnExcluir.Enabled = editando;
            lblDadosFornecedor.Text = editando
                ? "Editando fornecedor #" + fornecedorSelecionadoId.Value
                : "Novo fornecedor";
        }

        private void LimparFormulario()
        {
            limpandoFormulario = true;

            try
            {
                fornecedorSelecionadoId = null;
                erros.Clear();
                txtNome.Clear();
                txtCnpj.Clear();
                txtTelefone.Clear();
                txtEmail.Clear();
                dgvFornecedores.ClearSelection();

                if (dgvFornecedores.Rows.Count > 0)
                    dgvFornecedores.CurrentCell = null;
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
            UiTema.ApplySectionTitle(lblListaFornecedores);
            UiTema.ApplySectionTitle(lblDadosFornecedor);
            UiTema.ApplyGrid(dgvFornecedores);
        }
    }
}
