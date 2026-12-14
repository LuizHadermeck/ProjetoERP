using AlasComercialERP.Autenticacao;
using AlasComercialERP.DAO;
using AlasComercialERP.Forms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AlasComercialERP
{
    public partial class PrincipalForm : Form
    {
        private readonly Color menuColor = UiTema.Menu;
        private readonly Color menuHoverColor = UiTema.MenuHover;
        private readonly Color headerColor = UiTema.Primary;
        private readonly Color contentColor = UiTema.Background;
        private readonly Font menuFont = new Font("Segoe UI Semibold", 11F, FontStyle.Bold, GraphicsUnit.Point, ((byte)(0)));
        private Button currentButton;
        private Form activeForm;
        private Label subtituloLabel;

        public PrincipalForm()
        {
            InitializeComponent();
            fecharButton.Visible = false;
            ConfigurarTelaPrincipal();
            ConfigurarAtalhos();
            MontarPainelInicial();
            FormClosing += PrincipalForm_FormClosing;
        }

        private void ActivateButton(object senderBtn)
        {
            var botao = senderBtn as Button;
            if (botao == null || botao == currentButton)
                return;

            DisableButton();
            currentButton = botao;
            currentButton.BackColor = UiTema.Primary;
            currentButton.ForeColor = Color.White;
            currentButton.FlatAppearance.MouseOverBackColor = UiTema.Primary;
        }

        private void OpenChildForm(Func<Form> childFactory, object btnSender)
        {
            if (activeForm != null && btnSender == currentButton)
                return;

            FecharModuloAtivo();
            ActivateButton(btnSender);

            Form childForm = childFactory();

            activeForm = childForm;
            childForm.TopLevel = false;
            childForm.FormBorderStyle = FormBorderStyle.None;
            childForm.Dock = DockStyle.Fill;
            childForm.FormClosed += ChildForm_FormClosed;

            // O shell ja exibe titulo e subtitulo: o cabecalho proprio do modulo fica oculto
            // para nao repetir a mesma informacao em duas faixas coloridas.
            string titulo = childForm.Text;
            string subtitulo = string.Empty;
            Control[] cabecalho = childForm.Controls.Find("headerPanel", false);
            if (cabecalho.Length > 0)
            {
                Control[] tituloModulo = cabecalho[0].Controls.Find("lblTitulo", false);
                Control[] subtituloModulo = cabecalho[0].Controls.Find("lblSubtitulo", false);
                if (tituloModulo.Length > 0)
                    titulo = tituloModulo[0].Text;
                if (subtituloModulo.Length > 0)
                    subtitulo = subtituloModulo[0].Text;
                cabecalho[0].Visible = false;
            }

            this.centralPanel.Controls.Clear();
            this.centralPanel.Controls.Add(childForm);
            this.centralPanel.Tag = childForm;
            childForm.BringToFront();
            childForm.Show();

            DefinirCabecalho(titulo, subtitulo);
        }

        private void ChildForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            // Fechar pelo botao "Fechar" ou Esc dentro do modulo volta ao Inicio.
            if (sender == activeForm)
            {
                activeForm = null;
                Reset();
            }
        }

        private void FecharModuloAtivo()
        {
            if (activeForm == null)
                return;

            Form anterior = activeForm;
            activeForm = null;
            anterior.FormClosed -= ChildForm_FormClosed;
            anterior.Close();
        }

        private void DisableButton()
        {
            foreach (Control previousBtn in panelMenu.Controls)
            {
                if (previousBtn is Button button)
                {
                    button.BackColor = menuColor;
                    button.ForeColor = UiTema.MenuText;
                    button.Font = menuFont;
                    button.FlatAppearance.MouseOverBackColor = menuHoverColor;
                }
            }

            currentButton = null;
        }

        private void produtosButton_Click(object sender, EventArgs e)
        {
            OpenChildForm(() => new ProdutosForm(), sender);
        }

        private void clientesButton_Click(object sender, EventArgs e)
        {
            OpenChildForm(() => new ClientesForm(), sender);
        }

        private void fornecedoresButton_Click(object sender, EventArgs e)
        {
            OpenChildForm(() => new FornecedoresForm(), sender);
        }

        private void relatoriosButton_Click(object sender, EventArgs e)
        {
            OpenChildForm(() => new RelatoriosForm(), sender);
        }

        private void estoqueButton_Click(object sender, EventArgs e)
        {
            OpenChildForm(() => new EstoqueForm(), sender);
        }

        private void sistemaButton_Click(object sender, EventArgs e)
        {
            OpenChildForm(() => new SobreForm(), sender);
        }

        private void fecharButton_Click(object sender, EventArgs e)
        {
            FecharModuloAtivo();
            Reset();
        }

        private void Reset()
        {
            DisableButton();
            DefinirCabecalho("Início", "Visão geral do Alas Comercial ERP");
            fecharButton.Visible = false;
            MontarPainelInicial();
        }

        private void ConfigurarTelaPrincipal()
        {
            Text = "Alas Comercial ERP";
            MinimumSize = new Size(1100, 700);
            BackColor = contentColor;

            panelMenu.BackColor = menuColor;
            topMenuPanel.BackColor = UiTema.MenuTop;
            homePanel.BackColor = headerColor;
            centralPanel.BackColor = contentColor;

            // Logo alinhado a esquerda, na mesma linha do conteudo do menu.
            nomeLabel.AutoSize = false;
            nomeLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            nomeLabel.Location = new Point(18, 0);
            nomeLabel.Size = new Size(topMenuPanel.Width - 24, topMenuPanel.Height);
            nomeLabel.Text = "Alas Comercial\nERP";
            nomeLabel.Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold, GraphicsUnit.Point, ((byte)(0)));
            nomeLabel.ForeColor = Color.White;
            nomeLabel.TextAlign = ContentAlignment.MiddleLeft;

            homeLabel.AutoSize = false;
            homeLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            homeLabel.Font = UiTema.TitleFont(16F);
            homeLabel.ForeColor = Color.White;
            homeLabel.TextAlign = ContentAlignment.BottomLeft;
            homeLabel.Location = new Point(28, 10);
            homeLabel.Size = new Size(homePanel.Width - 56, 34);

            subtituloLabel = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = UiTema.BodyFont(10F),
                ForeColor = UiTema.HeaderSubtitle,
                TextAlign = ContentAlignment.TopLeft,
                Location = new Point(30, 46),
                Size = new Size(homePanel.Width - 60, 24)
            };
            homePanel.Controls.Add(subtituloLabel);
            DefinirCabecalho("Início", "Visão geral do Alas Comercial ERP");

            // Ordem do menu por tarefa: cadastros, operacao (estoque), analise (relatorios), sistema.
            panelMenu.Controls.SetChildIndex(relatoriosButton, 1);

            var atalhosMenu = new Dictionary<Button, string>
            {
                { produtosButton, "Produtos (Ctrl+1)" },
                { clientesButton, "Clientes (Ctrl+2)" },
                { fornecedoresButton, "Fornecedores (Ctrl+3)" },
                { estoqueButton, "Estoque (Ctrl+4)" },
                { relatoriosButton, "Relatórios (Ctrl+5)" },
                { sistemaButton, "Sistema (Ctrl+6)" }
            };

            foreach (Control control in panelMenu.Controls)
            {
                if (control is Button button)
                {
                    ConfigurarBotaoMenu(button);
                    string dica;
                    if (atalhosMenu.TryGetValue(button, out dica))
                        UiTema.DefinirDica(button, dica);
                }
            }
        }

        private void DefinirCabecalho(string titulo, string subtitulo)
        {
            homeLabel.Text = titulo;
            if (subtituloLabel != null)
                subtituloLabel.Text = subtitulo;
        }

        private void ConfigurarAtalhos()
        {
            UiTema.ConfigurarAtalhos(this, new Dictionary<Keys, Action>
            {
                { Keys.Control | Keys.D1, () => produtosButton.PerformClick() },
                { Keys.Control | Keys.D2, () => clientesButton.PerformClick() },
                { Keys.Control | Keys.D3, () => fornecedoresButton.PerformClick() },
                { Keys.Control | Keys.D4, () => estoqueButton.PerformClick() },
                { Keys.Control | Keys.D5, () => relatoriosButton.PerformClick() },
                { Keys.Control | Keys.D6, () => sistemaButton.PerformClick() }
            });
        }

        private void ConfigurarBotaoMenu(Button button)
        {
            button.BackColor = menuColor;
            button.ForeColor = UiTema.MenuText;
            button.Font = menuFont;
            button.Height = 52;
            button.Padding = new Padding(16, 0, 0, 0);
            button.Cursor = Cursors.Hand;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = menuHoverColor;
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(54, 59, 80);
        }

        private void MontarPainelInicial()
        {
            centralPanel.Controls.Clear();

            var dashboard = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = contentColor,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(38, 30, 38, 30)
            };
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 150F));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            string nome = SessaoUsuario.UsuarioAtual == null
                ? null
                : (string.IsNullOrWhiteSpace(SessaoUsuario.UsuarioAtual.NomeExibicao)
                    ? SessaoUsuario.UsuarioAtual.NomeUsuario
                    : SessaoUsuario.UsuarioAtual.NomeExibicao);

            var titulo = new Label
            {
                Dock = DockStyle.Top,
                Height = 50,
                Text = string.IsNullOrWhiteSpace(nome) ? "Bem-vindo ao Alas Comercial ERP" : "Bem-vindo, " + nome,
                Font = UiTema.TitleFont(24F),
                ForeColor = UiTema.Text,
                TextAlign = ContentAlignment.BottomLeft
            };

            var subtitulo = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = "Escolha um módulo no menu ou comece por um dos atalhos abaixo.",
                Font = UiTema.BodyFont(11F),
                ForeColor = UiTema.MutedText,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var tituloPanel = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            tituloPanel.Controls.Add(subtitulo);
            tituloPanel.Controls.Add(titulo);

            var cards = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = contentColor,
                Margin = new Padding(0, 6, 0, 0)
            };
            for (int i = 0; i < 4; i++)
                cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));

            Label produtosValor, clientesValor, estoqueValor;
            cards.Controls.Add(CriarCardInicial("Produtos", "—", "produtos cadastrados", produtosButton, out produtosValor), 0, 0);
            cards.Controls.Add(CriarCardInicial("Clientes", "—", "clientes cadastrados", clientesButton, out clientesValor), 1, 0);
            cards.Controls.Add(CriarCardInicial("Estoque baixo", "—", "produtos com até " + UiTema.LimiteEstoqueBaixo + " unidades", estoqueButton, out estoqueValor), 2, 0);
            Label relatoriosValor;
            cards.Controls.Add(CriarCardInicial("Relatórios", "Abrir", "indicadores e consultas", relatoriosButton, out relatoriosValor), 3, 0);

            var atalhos = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Atalhos: Ctrl+1 a Ctrl+6 abrem os módulos · Ctrl+N novo · Ctrl+S salvar · Ctrl+F buscar · F5 atualizar · Esc fecha o módulo",
                Font = UiTema.BodyFont(9.5F),
                ForeColor = UiTema.MutedText,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var aviso = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Font = UiTema.BodyFont(9.5F),
                ForeColor = UiTema.Warning,
                TextAlign = ContentAlignment.TopLeft
            };

            dashboard.Controls.Add(tituloPanel, 0, 0);
            dashboard.Controls.Add(cards, 0, 1);
            dashboard.Controls.Add(atalhos, 0, 2);
            dashboard.Controls.Add(aviso, 0, 3);

            centralPanel.Controls.Add(dashboard);
            CarregarIndicadores(produtosValor, clientesValor, estoqueValor, aviso);
        }

        private async void CarregarIndicadores(Label produtos, Label clientes, Label estoqueBaixo, Label aviso)
        {
            try
            {
                var resumo = await Task.Run(() =>
                {
                    var listaProdutos = new ProdutoDAO().Listar();
                    return new
                    {
                        Produtos = listaProdutos.Count,
                        Clientes = new ClienteDAO().Listar().Count,
                        EstoqueBaixo = listaProdutos.Count(p => p.Estoque <= UiTema.LimiteEstoqueBaixo)
                    };
                });

                if (produtos.IsDisposed)
                    return;

                produtos.Text = resumo.Produtos.ToString();
                clientes.Text = resumo.Clientes.ToString();
                estoqueBaixo.Text = resumo.EstoqueBaixo.ToString();
                estoqueBaixo.ForeColor = resumo.EstoqueBaixo > 0 ? UiTema.Warning : UiTema.Success;
            }
            catch (Exception)
            {
                if (!aviso.IsDisposed)
                    aviso.Text = "Não foi possível carregar os indicadores. Verifique a conexão com o banco de dados.";
            }
        }

        private Panel CriarCardInicial(string titulo, string valor, string descricao, Button destino, out Label valorLabel)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 16, 0),
                Padding = new Padding(20, 16, 20, 16),
                Cursor = Cursors.Hand
            };

            var tituloLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 26,
                Text = titulo,
                Font = UiTema.TitleFont(11F),
                ForeColor = UiTema.Text
            };

            valorLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 48,
                Text = valor,
                Font = UiTema.TitleFont(24F),
                ForeColor = UiTema.Primary,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var descricaoLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = descricao,
                Font = UiTema.BodyFont(9.5F),
                ForeColor = UiTema.MutedText
            };

            card.Controls.Add(descricaoLabel);
            card.Controls.Add(valorLabel);
            card.Controls.Add(tituloLabel);

            // O card inteiro e um atalho para o modulo correspondente.
            EventHandler abrir = (s, e) => destino.PerformClick();
            EventHandler realcar = (s, e) => card.BackColor = UiTema.PrimaryTint;
            EventHandler normal = (s, e) =>
            {
                if (!card.ClientRectangle.Contains(card.PointToClient(Cursor.Position)))
                    card.BackColor = Color.White;
            };

            foreach (Control parte in new Control[] { card, tituloLabel, valorLabel, descricaoLabel })
            {
                parte.Cursor = Cursors.Hand;
                parte.Click += abrir;
                parte.MouseEnter += realcar;
                parte.MouseLeave += normal;
                UiTema.DefinirDica(parte, "Abrir " + titulo.ToLower());
            }

            return card;
        }

        private void PrincipalForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason != CloseReason.UserClosing)
                return;

            DialogResult resposta = MessageBox.Show(
                "Deseja realmente fechar o Alas Comercial ERP?",
                "Confirmar saída",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (resposta != DialogResult.Yes)
                e.Cancel = true;
        }
    }
}
