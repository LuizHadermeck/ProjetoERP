using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AlasComercialERP
{
    public enum TipoStatus
    {
        Info,
        Sucesso,
        Aviso,
        Erro
    }

    public static class UiTema
    {
        public static readonly Color Background = Color.FromArgb(245, 247, 250);
        public static readonly Color Surface = Color.White;
        public static readonly Color Text = Color.FromArgb(31, 34, 46);
        public static readonly Color MutedText = Color.FromArgb(91, 98, 112);
        public static readonly Color Border = Color.FromArgb(203, 213, 225);
        public static readonly Color Menu = Color.FromArgb(31, 34, 46);
        public static readonly Color MenuTop = Color.FromArgb(24, 27, 38);
        public static readonly Color MenuHover = Color.FromArgb(43, 47, 64);
        public static readonly Color MenuText = Color.FromArgb(203, 213, 225);
        public static readonly Color GridLine = Color.FromArgb(226, 232, 240);

        // Cor de marca fixa. Teal 700: contraste 5,3:1 com texto branco (WCAG AA).
        public static readonly Color PrimaryFixa = Color.FromArgb(0, 121, 107);
        public static readonly Color PrimaryHover = Color.FromArgb(0, 105, 92);
        public static readonly Color PrimaryPressed = Color.FromArgb(0, 77, 64);
        public static readonly Color PrimaryTint = Color.FromArgb(224, 242, 241);
        public static readonly Color Selecao = Color.FromArgb(204, 232, 228);
        public static readonly Color HeaderSubtitle = Color.FromArgb(224, 242, 241);

        public static readonly Color Danger = Color.FromArgb(185, 28, 28);
        public static readonly Color DangerTint = Color.FromArgb(254, 242, 242);
        public static readonly Color Warning = Color.FromArgb(180, 83, 9);
        public static readonly Color WarningTint = Color.FromArgb(255, 247, 237);
        public static readonly Color Success = Color.FromArgb(21, 128, 61);
        public static readonly Color DisabledBack = Color.FromArgb(236, 239, 243);

        public const int LimiteEstoqueBaixo = 5;

        private static readonly ToolTip dicas = new ToolTip { AutoPopDelay = 8000, InitialDelay = 400, ReshowDelay = 200 };
        private static readonly ConditionalWeakTable<Button, Action<Button>> estilosBotao = new ConditionalWeakTable<Button, Action<Button>>();

        public static Color Primary
        {
            get { return PrimaryFixa; }
        }

        public static Color Secondary
        {
            get { return Color.FromArgb(39, 44, 58); }
        }

        public static Font TitleFont(float size)
        {
            return new Font("Segoe UI Semibold", size, FontStyle.Bold, GraphicsUnit.Point, 0);
        }

        public static Font BodyFont(float size)
        {
            return new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Point, 0);
        }

        public static void ApplyHeader(Panel header, Label title, Label subtitle)
        {
            if (header != null)
                header.BackColor = Primary;

            if (title != null)
            {
                title.Font = TitleFont(title.Font.Size < 12F ? 15F : title.Font.Size);
                title.ForeColor = Color.White;
            }

            if (subtitle != null)
            {
                subtitle.Font = BodyFont(subtitle.Font.Size < 9F ? 10F : subtitle.Font.Size);
                subtitle.ForeColor = HeaderSubtitle;
            }
        }

        public static void ApplySurface(params Control[] controls)
        {
            foreach (Control control in controls)
            {
                if (control == null)
                    continue;

                control.BackColor = Surface;
                control.Font = BodyFont(control.Font == null ? 10F : control.Font.Size);
            }
        }

        public static void ApplyFormControls(Control parent)
        {
            if (parent == null)
                return;

            foreach (Control control in parent.Controls)
            {
                if (control is Label label)
                {
                    label.ForeColor = Secondary;
                    if (label.Font.Size <= 10F)
                        label.Font = TitleFont(9.5F);
                }
                else if (control is TextBox textBox)
                {
                    textBox.BackColor = textBox.ReadOnly ? Background : Color.White;
                    textBox.ForeColor = Text;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    textBox.Font = BodyFont(10F);
                }
                else if (control is ComboBox comboBox)
                {
                    comboBox.BackColor = Color.White;
                    comboBox.ForeColor = Text;
                    comboBox.FlatStyle = FlatStyle.System;
                    comboBox.Font = BodyFont(10F);
                }
                else if (control is NumericUpDown numericUpDown)
                {
                    numericUpDown.BackColor = Color.White;
                    numericUpDown.ForeColor = Text;
                    numericUpDown.BorderStyle = BorderStyle.FixedSingle;
                    numericUpDown.Font = BodyFont(10F);
                    numericUpDown.TextAlign = HorizontalAlignment.Right;
                }

                if (control.HasChildren)
                    ApplyFormControls(control);
            }
        }

        public static void ApplyButtons(Control container)
        {
            if (container == null)
                return;

            foreach (Control control in container.Controls)
            {
                if (control is Button button)
                    ApplyButton(button);

                if (control.HasChildren)
                    ApplyButtons(control);
            }
        }

        /// <summary>Botao principal da tela: fundo preenchido com a cor de marca.</summary>
        public static void ApplyButton(Button button)
        {
            AplicarEstilo(button, b =>
            {
                b.BackColor = b.Enabled ? Primary : DisabledBack;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = b.Enabled ? 0 : 1;
                b.FlatAppearance.BorderColor = Border;
                b.FlatAppearance.MouseOverBackColor = PrimaryHover;
                b.FlatAppearance.MouseDownBackColor = PrimaryPressed;
            });
        }

        /// <summary>Acao de apoio (Novo, Atualizar, Fechar): contorno na cor de marca.</summary>
        public static void ApplySecondaryButton(Button button)
        {
            AplicarEstilo(button, b =>
            {
                b.BackColor = b.Enabled ? Surface : DisabledBack;
                b.ForeColor = Primary;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = b.Enabled ? Primary : Border;
                b.FlatAppearance.MouseOverBackColor = PrimaryTint;
                b.FlatAppearance.MouseDownBackColor = Selecao;
            });
        }

        /// <summary>Acao destrutiva (Excluir): contorno vermelho, nunca preenchido.</summary>
        public static void ApplyDangerButton(Button button)
        {
            AplicarEstilo(button, b =>
            {
                b.BackColor = b.Enabled ? Surface : DisabledBack;
                b.ForeColor = Danger;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = b.Enabled ? Danger : Border;
                b.FlatAppearance.MouseOverBackColor = DangerTint;
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(254, 226, 226);
            });
        }

        private static void AplicarEstilo(Button button, Action<Button> estilo)
        {
            if (button == null)
                return;

            button.Cursor = Cursors.Hand;
            button.FlatStyle = FlatStyle.Flat;
            button.Font = TitleFont(9.5F);
            button.UseVisualStyleBackColor = false;

            Action<Button> anterior;
            bool jaConfigurado = estilosBotao.TryGetValue(button, out anterior);
            if (jaConfigurado)
                estilosBotao.Remove(button);
            estilosBotao.Add(button, estilo);

            if (!jaConfigurado)
            {
                button.EnabledChanged += (s, e) =>
                {
                    Action<Button> atual;
                    if (estilosBotao.TryGetValue(button, out atual))
                        atual(button);
                };
            }

            estilo(button);
        }

        public static void ApplyGrid(DataGridView grid)
        {
            if (grid == null)
                return;

            grid.BackgroundColor = Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.EnableHeadersVisualStyles = false;
            grid.GridColor = GridLine;
            grid.RowHeadersVisible = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.RowTemplate.Height = 32;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 36;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Secondary;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = TitleFont(9F);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Secondary;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
            grid.DefaultCellStyle.Font = BodyFont(9.5F);
            grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.DefaultCellStyle.BackColor = Surface;
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.SelectionBackColor = Selecao;
            grid.DefaultCellStyle.SelectionForeColor = Text;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            grid.AlternatingRowsDefaultCellStyle.ForeColor = Text;
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Selecao;
            grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Text;
        }

        /// <summary>
        /// Configura uma coluna da grade: titulo, peso de largura, formato e alinhamento.
        /// Ignora colunas inexistentes para continuar funcionando se o modelo mudar.
        /// </summary>
        public static void ConfigurarColuna(DataGridView grid, string nome, string titulo, float peso,
            string formato = null, bool alinharDireita = false, bool visivel = true)
        {
            if (grid == null || !grid.Columns.Contains(nome))
                return;

            DataGridViewColumn coluna = grid.Columns[nome];
            coluna.Visible = visivel;
            coluna.HeaderText = titulo;
            coluna.FillWeight = peso;
            coluna.MinimumWidth = 48;

            if (formato != null)
                coluna.DefaultCellStyle.Format = formato;

            if (alinharDireita)
            {
                coluna.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                coluna.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }

        public static void ApplySectionTitle(Label label)
        {
            if (label == null)
                return;

            label.ForeColor = Text;
            label.Font = TitleFont(label.Font.Size < 11F ? 12F : label.Font.Size);
        }

        public static void ApplySummaryCards(Control container)
        {
            if (container == null)
                return;

            foreach (Control control in container.Controls)
            {
                if (control is Panel card)
                {
                    card.BackColor = Surface;
                    card.Padding = card.Padding == Padding.Empty ? new Padding(14) : card.Padding;

                    foreach (Control child in card.Controls)
                    {
                        if (child is Label label)
                            label.ForeColor = label.Font.Size >= 18F ? Primary : MutedText;
                    }
                }
            }
        }

        public static void DefinirDica(Control control, string texto)
        {
            if (control != null)
                dicas.SetToolTip(control, texto);
        }

        /// <summary>
        /// Linha de status nao modal no rodape da tela. Substitui MessageBox de sucesso,
        /// que interrompia o fluxo a cada operacao.
        /// </summary>
        public static Label CriarLabelStatus(Control container, Control ultimoBotaoEsquerda, Control botaoDireita)
        {
            int esquerda = ultimoBotaoEsquerda.Right + 18;
            int direita = botaoDireita != null ? botaoDireita.Left - 18 : container.ClientSize.Width - 18;

            var status = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                Location = new Point(esquerda, ultimoBotaoEsquerda.Top),
                Size = new Size(Math.Max(60, direita - esquerda), ultimoBotaoEsquerda.Height),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = TitleFont(9.5F),
                BackColor = Color.Transparent,
                ForeColor = MutedText
            };

            container.Controls.Add(status);
            return status;
        }

        public static void MostrarStatus(Label status, string mensagem, TipoStatus tipo)
        {
            if (status == null || status.IsDisposed)
                return;

            switch (tipo)
            {
                case TipoStatus.Sucesso: status.ForeColor = Success; break;
                case TipoStatus.Aviso: status.ForeColor = Warning; break;
                case TipoStatus.Erro: status.ForeColor = Danger; break;
                default: status.ForeColor = MutedText; break;
            }

            string prefixo = tipo == TipoStatus.Sucesso ? "✓ " : (tipo == TipoStatus.Erro || tipo == TipoStatus.Aviso ? "! " : "");
            status.Text = prefixo + mensagem;
            DefinirDica(status, mensagem);

            var anterior = status.Tag as Timer;
            if (anterior != null)
            {
                anterior.Stop();
                anterior.Dispose();
            }

            if (tipo == TipoStatus.Erro)
            {
                status.Tag = null;
                return;
            }

            var timer = new Timer { Interval = 8000 };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                timer.Dispose();
                if (!status.IsDisposed && status.Tag == timer)
                {
                    status.Text = string.Empty;
                    status.Tag = null;
                }
            };
            status.Tag = timer;
            timer.Start();
        }

        /// <summary>Mensagem de erro com orientacao para o usuario e o detalhe tecnico separado.</summary>
        public static void MostrarErro(IWin32Window dono, string oQueFalhou, Exception ex)
        {
            MessageBox.Show(
                dono,
                oQueFalhou + "\n\nVerifique se o banco de dados está disponível e tente novamente. " +
                "Se o problema continuar, informe o detalhe abaixo ao suporte.\n\nDetalhe técnico: " + ex.Message,
                "Não foi possível concluir",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        /// <summary>Mensagem exibida sobre a grade quando ela nao tem linhas.</summary>
        public static Label CriarEstadoVazio(DataGridView grid)
        {
            var vazio = new Label
            {
                AutoSize = false,
                Visible = false,
                Location = new Point(0, grid.ColumnHeadersHeight + 12),
                Size = new Size(grid.Width, 64),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                TextAlign = ContentAlignment.TopCenter,
                Font = BodyFont(10F),
                ForeColor = MutedText,
                BackColor = Surface,
                Padding = new Padding(24, 0, 24, 0)
            };

            grid.Controls.Add(vazio);
            return vazio;
        }

        public static void AtualizarEstadoVazio(Label vazio, DataGridView grid, string mensagem)
        {
            if (vazio == null || grid == null)
                return;

            vazio.Text = mensagem;
            vazio.Visible = grid.Rows.Count == 0;
        }

        /// <summary>Caixa de busca no canto direito do cabecalho da lista.</summary>
        public static TextBox CriarCampoBusca(Control container, Label tituloLista, string textoAjuda)
        {
            const int largura = 220;
            var busca = new TextBox
            {
                Width = largura,
                Font = BodyFont(10F),
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            busca.Location = new Point(container.ClientSize.Width - container.Padding.Right - largura - 3, tituloLista.Top - 2);

            var rotulo = new Label
            {
                AutoSize = true,
                Text = "Buscar",
                Font = TitleFont(9.5F),
                ForeColor = Secondary,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            container.Controls.Add(busca);
            container.Controls.Add(rotulo);
            rotulo.Location = new Point(busca.Left - rotulo.PreferredWidth - 6, tituloLista.Top + 1);

            DefinirTextoAjuda(busca, textoAjuda);
            DefinirDica(busca, textoAjuda + " (Ctrl+F)");
            return busca;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        /// <summary>Texto de ajuda (placeholder) nativo do Windows; ignorado onde nao houver suporte.</summary>
        public static void DefinirTextoAjuda(TextBox textBox, string texto)
        {
            const int EM_SETCUEBANNER = 0x1501;
            EventHandler aplicar = (s, e) =>
            {
                try
                {
                    SendMessage(textBox.Handle, EM_SETCUEBANNER, (IntPtr)1, texto);
                }
                catch (Exception)
                {
                    // Plataformas sem user32 (ex.: Mono no Linux) apenas ficam sem placeholder.
                }
            };

            if (textBox.IsHandleCreated)
                aplicar(textBox, EventArgs.Empty);
            else
                textBox.HandleCreated += aplicar;
        }

        /// <summary>
        /// Registra atalhos de teclado no formulario. Funciona tambem quando o formulario
        /// esta embutido no PrincipalForm (o formulario interno recebe a tecla primeiro).
        /// </summary>
        public static void ConfigurarAtalhos(Form form, IDictionary<Keys, Action> atalhos)
        {
            form.KeyPreview = true;
            form.KeyDown += (s, e) =>
            {
                Action acao;
                if (!atalhos.TryGetValue(e.KeyData, out acao))
                    return;

                if (e.KeyData == Keys.Escape)
                {
                    var combo = form.ActiveControl as ComboBox;
                    if (combo != null && combo.DroppedDown)
                        return;
                }

                acao();
                e.Handled = true;
                e.SuppressKeyPress = true;
            };
        }

        public static void Clicar(Button button)
        {
            if (button != null && button.Enabled && button.Visible)
                button.PerformClick();
        }

        public static string Plural(int quantidade, string singular, string plural)
        {
            return quantidade + " " + (quantidade == 1 ? singular : plural);
        }

        public static bool ContemTexto(string valor, string termo)
        {
            return valor != null && valor.IndexOf(termo, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }
    }

    /// <summary>Validacoes e formatacoes de campos comuns em cadastros brasileiros.</summary>
    public static class UiValidacao
    {
        public static string SomenteDigitos(string valor)
        {
            return valor == null ? string.Empty : new string(valor.Where(char.IsDigit).ToArray());
        }

        public static string FormatarCpfCnpj(string valor)
        {
            string digitos = SomenteDigitos(valor);
            if (digitos.Length == 11)
                return Convert.ToUInt64(digitos).ToString(@"000\.000\.000\-00");
            if (digitos.Length == 14)
                return Convert.ToUInt64(digitos).ToString(@"00\.000\.000\/0000\-00");
            return valor == null ? string.Empty : valor.Trim();
        }

        public static string FormatarTelefone(string valor)
        {
            string digitos = SomenteDigitos(valor);
            if (digitos.Length == 10)
                return "(" + digitos.Substring(0, 2) + ") " + digitos.Substring(2, 4) + "-" + digitos.Substring(6);
            if (digitos.Length == 11)
                return "(" + digitos.Substring(0, 2) + ") " + digitos.Substring(2, 5) + "-" + digitos.Substring(7);
            return valor == null ? string.Empty : valor.Trim();
        }

        /// <summary>Retorna a mensagem de erro, ou null quando o valor e valido (vazio e permitido).</summary>
        public static string ValidarCpfCnpj(string valor, bool aceitaCpf)
        {
            string digitos = SomenteDigitos(valor);
            if (digitos.Length == 0 || digitos.Length == 14 || (aceitaCpf && digitos.Length == 11))
                return null;

            return aceitaCpf
                ? "Informe um CPF (11 dígitos) ou CNPJ (14 dígitos)."
                : "Informe um CNPJ com 14 dígitos.";
        }

        public static string ValidarTelefone(string valor)
        {
            int total = SomenteDigitos(valor).Length;
            return total == 0 || total == 10 || total == 11
                ? null
                : "Informe o telefone com DDD (10 ou 11 dígitos).";
        }

        public static string ValidarEmail(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;

            return Regex.IsMatch(valor.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")
                ? null
                : "Informe um e-mail válido, por exemplo nome@empresa.com.br.";
        }

        /// <summary>Formata o campo ao sair dele, sem atrapalhar a digitacao.</summary>
        public static void FormatarAoSair(TextBox textBox, Func<string, string> formatador)
        {
            textBox.Leave += (s, e) => textBox.Text = formatador(textBox.Text);
        }

        public static ErrorProvider CriarErrorProvider(ContainerControl dono)
        {
            return new ErrorProvider(dono)
            {
                BlinkStyle = ErrorBlinkStyle.NeverBlink
            };
        }

        /// <summary>Aplica as mensagens de erro nos campos. Retorna true se nao houver erro.</summary>
        public static bool Aplicar(ErrorProvider erros, IEnumerable<KeyValuePair<Control, string>> validacoes)
        {
            Control primeiroComErro = null;

            foreach (var item in validacoes)
            {
                erros.SetIconPadding(item.Key, 4);
                erros.SetError(item.Key, item.Value ?? string.Empty);
                if (item.Value != null && primeiroComErro == null)
                    primeiroComErro = item.Key;
            }

            if (primeiroComErro != null)
                primeiroComErro.Focus();

            return primeiroComErro == null;
        }
    }
}
