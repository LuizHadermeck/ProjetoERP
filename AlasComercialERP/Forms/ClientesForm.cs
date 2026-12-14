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
    public partial class ClientesForm : Form
    {
        private readonly ClienteDAO clienteDao = new ClienteDAO();
        private readonly BindingSource clientesBindingSource = new BindingSource();
        private List<Cliente> todosClientes = new List<Cliente>();
        private int? clienteSelecionadoId;
        private bool limpandoFormulario;
        private Label statusLabel;
        private Label vazioLabel;
        private TextBox buscaTextBox;
        private ErrorProvider erros;

        public ClientesForm()
        {
            InitializeComponent();
            ConfigurarTela();
            LoadTheme();
            ListarClientes();
        }

        private void ConfigurarTela()
        {
            dgvClientes.AutoGenerateColumns = true;
            dgvClientes.DataSource = clientesBindingSource;
            dgvClientes.SelectionChanged += DgvClientes_SelectionChanged;
            dgvClientes.CellDoubleClick += DgvClientes_CellDoubleClick;

            btnNovo.Click += BtnNovo_Click;
            btnSalvar.Click += BtnSalvar_Click;
            btnAlterar.Click += BtnAlterar_Click;
            btnExcluir.Click += BtnExcluir_Click;
            btnListar.Click += BtnListar_Click;
            btnFechar.Click += BtnFechar_Click;

            lblNome.Text = "Nome *";
            UiValidacao.FormatarAoSair(txtCpfCnpj, UiValidacao.FormatarCpfCnpj);
            UiValidacao.FormatarAoSair(txtTelefone, UiValidacao.FormatarTelefone);

            erros = UiValidacao.CriarErrorProvider(this);
            statusLabel = UiTema.CriarLabelStatus(actionPanel, btnListar, btnFechar);
            vazioLabel = UiTema.CriarEstadoVazio(dgvClientes);
            buscaTextBox = UiTema.CriarCampoBusca(gridPanel, lblListaClientes, "Nome, documento, telefone ou e-mail");
            buscaTextBox.TextChanged += (s, e) => AplicarFiltro();

            UiTema.DefinirDica(txtCpfCnpj, "Digite só os números: o documento é formatado ao sair do campo.");
            UiTema.DefinirDica(txtTelefone, "Digite o DDD e o número: o telefone é formatado ao sair do campo.");
            UiTema.DefinirDica(btnNovo, "Limpar o formulário para um novo cliente (Ctrl+N)");
            UiTema.DefinirDica(btnSalvar, "Cadastrar o novo cliente (Ctrl+S)");
            UiTema.DefinirDica(btnAlterar, "Salvar as alterações do cliente selecionado (Ctrl+S)");
            UiTema.DefinirDica(btnExcluir, "Excluir o cliente selecionado");
            UiTema.DefinirDica(btnListar, "Recarregar a lista (F5)");
            UiTema.DefinirDica(btnFechar, "Fechar o módulo (Esc)");

            UiTema.ConfigurarAtalhos(this, new Dictionary<Keys, Action>
            {
                { Keys.Control | Keys.N, () => UiTema.Clicar(btnNovo) },
                { Keys.Control | Keys.S, () => UiTema.Clicar(clienteSelecionadoId.HasValue ? btnAlterar : btnSalvar) },
                { Keys.F5, () => UiTema.Clicar(btnListar) },
                { Keys.Control | Keys.F, () => buscaTextBox.Focus() },
                { Keys.Escape, CancelarOuFechar }
            });

            AtualizarModo();
        }

        private async void ListarClientes()
        {
            await ListarClientesAsync(null);
        }

        private async Task ListarClientesAsync(int? manterSelecionadoId)
        {
            try
            {
                UseWaitCursor = true;
                var clientes = await Task.Run(() => clienteDao.Listar());

                if (IsDisposed)
                    return;

                todosClientes = clientes;
                if (manterSelecionadoId.HasValue && clientes.Any(c => c.IdCliente == manterSelecionadoId.Value))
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
                    UiTema.MostrarErro(this, "Não foi possível carregar os clientes.", ex);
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
            List<Cliente> lista = string.IsNullOrEmpty(termo)
                ? todosClientes
                : todosClientes.Where(c =>
                        UiTema.ContemTexto(c.Nome, termo) ||
                        UiTema.ContemTexto(c.Email, termo) ||
                        UiTema.ContemTexto(c.CPF_CNPJ, termo) ||
                        UiTema.ContemTexto(c.Telefone, termo) ||
                        (termoDigitos.Length >= 3 &&
                            (UiValidacao.SomenteDigitos(c.CPF_CNPJ).Contains(termoDigitos) ||
                             UiValidacao.SomenteDigitos(c.Telefone).Contains(termoDigitos))))
                    .ToList();

            limpandoFormulario = true;
            try
            {
                clientesBindingSource.DataSource = lista;
                FormatarGrade();
                dgvClientes.ClearSelection();
                if (dgvClientes.Rows.Count > 0)
                    dgvClientes.CurrentCell = null;
            }
            finally
            {
                limpandoFormulario = false;
            }

            lblListaClientes.Text = string.IsNullOrEmpty(termo)
                ? "Clientes cadastrados (" + todosClientes.Count + ")"
                : "Clientes encontrados (" + lista.Count + " de " + todosClientes.Count + ")";

            UiTema.AtualizarEstadoVazio(vazioLabel, dgvClientes, string.IsNullOrEmpty(termo)
                ? "Nenhum cliente cadastrado ainda.\nPreencha o formulário ao lado e clique em Salvar."
                : "Nenhum cliente encontrado para \"" + termo + "\".");
        }

        private void FormatarGrade()
        {
            if (dgvClientes.Columns.Count == 0)
                return;

            UiTema.ConfigurarColuna(dgvClientes, "IdCliente", "Código", 40, alinharDireita: true);
            UiTema.ConfigurarColuna(dgvClientes, "Nome", "Cliente", 140);
            UiTema.ConfigurarColuna(dgvClientes, "CPF_CNPJ", "CPF/CNPJ", 110);
            UiTema.ConfigurarColuna(dgvClientes, "Telefone", "Telefone", 95);
            UiTema.ConfigurarColuna(dgvClientes, "Email", "E-mail", 130);
            UiTema.ConfigurarColuna(dgvClientes, "Endereco", "Endereço", 130);
        }

        private void BtnNovo_Click(object sender, EventArgs e)
        {
            LimparFormulario();
            txtNome.Focus();
        }

        private async void BtnSalvar_Click(object sender, EventArgs e)
        {
            if (!TryCriarCliente(out Cliente cliente))
                return;

            try
            {
                UseWaitCursor = true;
                await Task.Run(() => clienteDao.Inserir(cliente));
                if (IsDisposed)
                    return;

                await ListarClientesAsync(null);
                UiTema.MostrarStatus(statusLabel, "Cliente \"" + cliente.Nome + "\" cadastrado. Formulário pronto para o próximo.", TipoStatus.Sucesso);
                txtNome.Focus();
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível salvar o cliente.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private async void BtnAlterar_Click(object sender, EventArgs e)
        {
            if (!clienteSelecionadoId.HasValue)
            {
                UiTema.MostrarStatus(statusLabel, "Selecione um cliente na lista para alterar.", TipoStatus.Aviso);
                return;
            }

            if (!TryCriarCliente(out Cliente cliente))
                return;

            cliente.IdCliente = clienteSelecionadoId.Value;

            try
            {
                UseWaitCursor = true;
                await Task.Run(() => clienteDao.Alterar(cliente));
                if (IsDisposed)
                    return;

                await ListarClientesAsync(cliente.IdCliente);
                UiTema.MostrarStatus(statusLabel, "Alterações do cliente \"" + cliente.Nome + "\" salvas.", TipoStatus.Sucesso);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível salvar as alterações do cliente.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private async void BtnExcluir_Click(object sender, EventArgs e)
        {
            if (!clienteSelecionadoId.HasValue)
            {
                UiTema.MostrarStatus(statusLabel, "Selecione um cliente na lista para excluir.", TipoStatus.Aviso);
                return;
            }

            string nome = txtNome.Text.Trim();
            var confirmacao = MessageBox.Show(
                "Excluir o cliente \"" + nome + "\"?\n\nEsta ação não pode ser desfeita.",
                "Confirmar exclusão",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (confirmacao != DialogResult.Yes)
                return;

            int id = clienteSelecionadoId.Value;

            try
            {
                UseWaitCursor = true;
                await Task.Run(() => clienteDao.Excluir(id));
                if (IsDisposed)
                    return;

                await ListarClientesAsync(null);
                UiTema.MostrarStatus(statusLabel, "Cliente \"" + nome + "\" excluído.", TipoStatus.Sucesso);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiTema.MostrarErro(this, "Não foi possível excluir o cliente. Ele pode ter vendas registradas.", ex);
            }
            finally
            {
                if (!IsDisposed)
                    UseWaitCursor = false;
            }
        }

        private void BtnListar_Click(object sender, EventArgs e)
        {
            ListarClientes();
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

            if (clienteSelecionadoId.HasValue)
            {
                LimparFormulario();
                UiTema.MostrarStatus(statusLabel, "Edição cancelada.", TipoStatus.Info);
                return;
            }

            UiTema.Clicar(btnFechar);
        }

        private void DgvClientes_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                PreencherFormularioSelecionado();
                txtNome.Focus();
            }
        }

        private void DgvClientes_SelectionChanged(object sender, EventArgs e)
        {
            PreencherFormularioSelecionado();
        }

        private void PreencherFormularioSelecionado()
        {
            if (limpandoFormulario)
                return;

            if (!(dgvClientes.CurrentRow?.DataBoundItem is Cliente cliente))
                return;

            erros.Clear();
            clienteSelecionadoId = cliente.IdCliente;
            txtNome.Text = cliente.Nome;
            txtCpfCnpj.Text = cliente.CPF_CNPJ;
            txtTelefone.Text = cliente.Telefone;
            txtEmail.Text = cliente.Email;
            txtEndereco.Text = cliente.Endereco;
            AtualizarModo();
        }

        private void SelecionarNaGrade(int idCliente)
        {
            foreach (DataGridViewRow row in dgvClientes.Rows)
            {
                if (row.DataBoundItem is Cliente cliente && cliente.IdCliente == idCliente)
                {
                    dgvClientes.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                    row.Selected = true;
                    PreencherFormularioSelecionado();
                    return;
                }
            }
        }

        private bool TryCriarCliente(out Cliente cliente)
        {
            cliente = null;

            txtCpfCnpj.Text = UiValidacao.FormatarCpfCnpj(txtCpfCnpj.Text);
            txtTelefone.Text = UiValidacao.FormatarTelefone(txtTelefone.Text);

            string nome = txtNome.Text.Trim();
            bool valido = UiValidacao.Aplicar(erros, new[]
            {
                new KeyValuePair<Control, string>(txtNome, string.IsNullOrWhiteSpace(nome) ? "Informe o nome do cliente." : null),
                new KeyValuePair<Control, string>(txtCpfCnpj, UiValidacao.ValidarCpfCnpj(txtCpfCnpj.Text, true)),
                new KeyValuePair<Control, string>(txtTelefone, UiValidacao.ValidarTelefone(txtTelefone.Text)),
                new KeyValuePair<Control, string>(txtEmail, UiValidacao.ValidarEmail(txtEmail.Text))
            });

            if (!valido)
            {
                UiTema.MostrarStatus(statusLabel, "Corrija os campos destacados para continuar.", TipoStatus.Aviso);
                return false;
            }

            cliente = new Cliente
            {
                Nome = nome,
                CPF_CNPJ = txtCpfCnpj.Text.Trim(),
                Telefone = txtTelefone.Text.Trim(),
                Email = txtEmail.Text.Trim(),
                Endereco = txtEndereco.Text.Trim()
            };

            return true;
        }

        private void AtualizarModo()
        {
            bool editando = clienteSelecionadoId.HasValue;
            btnSalvar.Enabled = !editando;
            btnAlterar.Enabled = editando;
            btnExcluir.Enabled = editando;
            lblDadosCliente.Text = editando
                ? "Editando cliente #" + clienteSelecionadoId.Value
                : "Novo cliente";
        }

        private void LimparFormulario()
        {
            limpandoFormulario = true;

            try
            {
                clienteSelecionadoId = null;
                erros.Clear();
                txtNome.Clear();
                txtCpfCnpj.Clear();
                txtTelefone.Clear();
                txtEmail.Clear();
                txtEndereco.Clear();
                dgvClientes.ClearSelection();

                if (dgvClientes.Rows.Count > 0)
                    dgvClientes.CurrentCell = null;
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
            UiTema.ApplySectionTitle(lblListaClientes);
            UiTema.ApplySectionTitle(lblDadosCliente);
            UiTema.ApplyGrid(dgvClientes);
        }
    }
}
