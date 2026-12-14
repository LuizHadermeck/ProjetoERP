using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Drawing;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using AlasComercialERP.Autenticacao;

namespace AlasComercialERP.Forms
{
    public partial class SobreForm : Form
    {
        private static readonly string[,] Atalhos =
        {
            { "Ctrl+1 … 6", "Abrir os módulos do menu" },
            { "Ctrl+N", "Novo cadastro" },
            { "Ctrl+S", "Salvar ou alterar" },
            { "Ctrl+F", "Buscar na lista" },
            { "F5", "Atualizar a lista" },
            { "Esc", "Cancelar edição / fechar módulo" },
            { "Enter", "Entrar (tela de login)" }
        };

        private Label lblUsuarioValor;
        private Label lblBancoValor;

        public SobreForm()
        {
            InitializeComponent();
            CriarLinhasSessao();
            MontarAtalhos();
            CarregarInformacoes();
            LoadTheme();
            btnFechar.Click += BtnFechar_Click;
            Load += (s, e) => ActiveControl = btnFechar;

            UiTema.DefinirDica(btnFechar, "Fechar o módulo (Esc)");
            UiTema.ConfigurarAtalhos(this, new Dictionary<Keys, Action>
            {
                { Keys.Escape, () => UiTema.Clicar(btnFechar) }
            });
        }

        private void CriarLinhasSessao()
        {
            int espaco = lblVersao.Top - lblProduto.Top;

            lblUsuarioValor = CriarLinha("Usuário", lblCopyright.Top + espaco);
            lblBancoValor = CriarLinha("Banco de dados", lblCopyright.Top + espaco * 2);
        }

        private Label CriarLinha(string titulo, int topo)
        {
            var rotulo = new Label
            {
                AutoSize = true,
                Text = titulo,
                Font = lblCopyright.Font,
                Location = new Point(lblCopyright.Left, topo)
            };

            var valor = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                Font = lblCopyrightValor.Font,
                Location = new Point(lblCopyrightValor.Left, topo - 2),
                Size = new Size(infoPanel.ClientSize.Width - lblCopyrightValor.Left - 24, lblCopyrightValor.Height + 2),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            infoPanel.Controls.Add(rotulo);
            infoPanel.Controls.Add(valor);
            return valor;
        }

        private void MontarAtalhos()
        {
            // Os modulos ja estao no menu lateral; aqui fica a ajuda que nao aparece em outro lugar.
            foreach (Label antigo in new[] { lblModuloCadastros, lblModuloRelatorios, lblModuloEstoque, lblModuloSistema })
                antigo.Visible = false;

            int topo = lblModuloCadastros.Top;
            for (int i = 0; i < Atalhos.GetLength(0); i++)
            {
                modulesPanel.Controls.Add(new Label
                {
                    AutoSize = true,
                    Text = Atalhos[i, 0],
                    Font = UiTema.TitleFont(9.5F),
                    ForeColor = UiTema.Text,
                    Location = new Point(lblModuloCadastros.Left, topo)
                });

                modulesPanel.Controls.Add(new Label
                {
                    AutoSize = false,
                    AutoEllipsis = true,
                    Text = Atalhos[i, 1],
                    Font = UiTema.BodyFont(9.5F),
                    ForeColor = UiTema.MutedText,
                    Location = new Point(lblModuloCadastros.Left + 92, topo),
                    Size = new Size(modulesPanel.ClientSize.Width - lblModuloCadastros.Left - 92 - 12, 20),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                });

                topo += 30;
            }
        }

        private void CarregarInformacoes()
        {
            Text = "Sistema";
            lblProdutoValor.Text = "Alas Comercial ERP";
            lblVersaoValor.Text = AssemblyVersion;
            lblEmpresaValor.Text = ValorOuPadrao(AssemblyCompany, "Alas Comercial");
            lblCopyrightValor.Text = Regex.Replace(ValorOuPadrao(AssemblyCopyright, "Copyright © 2026"), @"\s+", " ");

            CarregarUsuario();
            lblBancoValor.Text = DescreverBanco();
            UiTema.DefinirDica(lblBancoValor, lblBancoValor.Text);

            txtDescricao.Text =
                "Sistema ERP comercial para controle de produtos, clientes, fornecedores, estoque e relatórios operacionais." +
                Environment.NewLine + Environment.NewLine +
                "Desenvolvido para apoiar a organização das rotinas comerciais da empresa de forma simples, centralizada e eficiente.";
        }

        private void CarregarUsuario()
        {
            var usuario = SessaoUsuario.UsuarioAtual;
            if (usuario == null)
            {
                lblUsuarioValor.Text = "Nenhuma sessão ativa";
                return;
            }

            lblUsuarioValor.Text = string.IsNullOrWhiteSpace(usuario.NomeExibicao)
                ? usuario.NomeUsuario
                : usuario.NomeExibicao + " (" + usuario.NomeUsuario + ")";
        }

        private static string DescreverBanco()
        {
            try
            {
                string conexao = ConfigurationManager.ConnectionStrings["AlasComercialERP"]?.ConnectionString;
                if (string.IsNullOrWhiteSpace(conexao))
                    return "Conexão não configurada no App.config";

                // Mostra apenas servidor e banco: nunca usuario ou senha da string de conexao.
                var dados = new SqlConnectionStringBuilder(conexao);
                return dados.InitialCatalog + " em " + dados.DataSource;
            }
            catch (Exception)
            {
                return "Conexão configurada no App.config";
            }
        }

        private string ValorOuPadrao(string valor, string padrao)
        {
            return string.IsNullOrWhiteSpace(valor) ? padrao : valor;
        }

        private void BtnFechar_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void LoadTheme()
        {
            BackColor = UiTema.Background;
            UiTema.ApplyHeader(headerPanel, lblTitulo, lblSubtitulo);
            UiTema.ApplySurface(infoPanel, modulesPanel, actionPanel);
            UiTema.ApplyFormControls(infoPanel);
            UiTema.ApplySectionTitle(lblModulos);
            UiTema.ApplyButtons(actionPanel);
            UiTema.ApplySecondaryButton(btnFechar);

            foreach (Control control in infoPanel.Controls)
            {
                // Valores em texto regular; rotulos em semibold.
                if (control is Label valor && control.Left >= lblProdutoValor.Left)
                {
                    valor.Font = UiTema.BodyFont(10F);
                    valor.ForeColor = UiTema.Text;
                }
            }

            txtDescricao.BackColor = UiTema.Surface;
            txtDescricao.ForeColor = UiTema.MutedText;
            txtDescricao.Font = UiTema.BodyFont(10F);
            txtDescricao.BorderStyle = BorderStyle.None;
            txtDescricao.TabStop = false;
            txtDescricao.SelectionLength = 0;
        }

        private string AssemblyVersion
        {
            get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(); }
        }

        private string AssemblyCopyright
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyCopyrightAttribute), false);
                return attributes.Length == 0 ? "" : ((AssemblyCopyrightAttribute)attributes[0]).Copyright;
            }
        }

        private string AssemblyCompany
        {
            get
            {
                object[] attributes = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyCompanyAttribute), false);
                return attributes.Length == 0 ? "" : ((AssemblyCompanyAttribute)attributes[0]).Company;
            }
        }
    }
}
