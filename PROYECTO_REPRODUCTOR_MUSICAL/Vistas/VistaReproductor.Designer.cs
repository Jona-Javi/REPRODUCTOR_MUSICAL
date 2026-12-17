namespace PROYECTO_REPRODUCTOR_MUSICAL.Vistas
{
    partial class VistaReproductor
    {
        private System.ComponentModel.IContainer componentes = null;
        private System.Windows.Forms.TableLayoutPanel distribucionPrincipal;
        private System.Windows.Forms.TableLayoutPanel distribucionContenido;
        private System.Windows.Forms.Panel panelCabecera;
        private System.Windows.Forms.Panel panelLateral;
        private System.Windows.Forms.Panel panelEscenario;
        private System.Windows.Forms.Panel panelPie;
        private System.Windows.Forms.Panel panelTituloVisual;
        private System.Windows.Forms.TableLayoutPanel distribucionPie;
        private System.Windows.Forms.FlowLayoutPanel controlesReproduccion;
        private System.Windows.Forms.Label etiquetaMarca;
        private System.Windows.Forms.Label etiquetaSubtitulo;
        private System.Windows.Forms.Label etiquetaEstado;
        private System.Windows.Forms.Label etiquetaSeccion;
        private System.Windows.Forms.Label etiquetaPista;
        private System.Windows.Forms.Label etiquetaNombrePista;
        private System.Windows.Forms.Label etiquetaDuracionPista;
        private System.Windows.Forms.Label etiquetaLista;
        private System.Windows.Forms.ListBox listaReproduccion;
        private System.Windows.Forms.Label etiquetaModo;
        private System.Windows.Forms.Label etiquetaPaleta;
        private System.Windows.Forms.Label etiquetaAnalisis;
        private System.Windows.Forms.Label etiquetaDetalleAnalisis;
        private System.Windows.Forms.Label etiquetaTituloVisual;
        private System.Windows.Forms.Label etiquetaSubtituloVisual;
        private System.Windows.Forms.Label etiquetaTiempo;
        private System.Windows.Forms.Label etiquetaVolumen;
        private System.Windows.Forms.Label etiquetaPorcentajeVolumen;
        private System.Windows.Forms.Label etiquetaEstadoSenal;
        private System.Windows.Forms.Button botonAbrir;
        private System.Windows.Forms.Button botonCarpeta;
        private System.Windows.Forms.Button botonTema;
        private System.Windows.Forms.Button botonAnterior;
        private System.Windows.Forms.Button botonReproducir;
        private System.Windows.Forms.Button botonSiguiente;
        private System.Windows.Forms.Button botonPausar;
        private System.Windows.Forms.Button botonDetener;
        private System.Windows.Forms.ComboBox selectorModo;
        private System.Windows.Forms.ComboBox selectorPaleta;
        private System.Windows.Forms.TrackBar controlVolumen;
        private System.Windows.Forms.ProgressBar barraProgreso;
        private VisualizadorGrafico lienzoVisualizador;

        protected override void Dispose(bool disposing)
        {
            if (disposing && componentes != null)
                componentes.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.componentes = new System.ComponentModel.Container();
            this.distribucionPrincipal = new System.Windows.Forms.TableLayoutPanel();
            this.distribucionContenido = new System.Windows.Forms.TableLayoutPanel();
            this.panelCabecera = new System.Windows.Forms.Panel();
            this.botonTema = new System.Windows.Forms.Button();
            this.etiquetaEstado = new System.Windows.Forms.Label();
            this.etiquetaSubtitulo = new System.Windows.Forms.Label();
            this.etiquetaMarca = new System.Windows.Forms.Label();
            this.panelLateral = new System.Windows.Forms.Panel();
            this.etiquetaDetalleAnalisis = new System.Windows.Forms.Label();
            this.etiquetaAnalisis = new System.Windows.Forms.Label();
            this.selectorPaleta = new System.Windows.Forms.ComboBox();
            this.etiquetaPaleta = new System.Windows.Forms.Label();
            this.selectorModo = new System.Windows.Forms.ComboBox();
            this.etiquetaModo = new System.Windows.Forms.Label();
            this.botonCarpeta = new System.Windows.Forms.Button();
            this.botonAbrir = new System.Windows.Forms.Button();
            this.listaReproduccion = new System.Windows.Forms.ListBox();
            this.etiquetaLista = new System.Windows.Forms.Label();
            this.etiquetaDuracionPista = new System.Windows.Forms.Label();
            this.etiquetaNombrePista = new System.Windows.Forms.Label();
            this.etiquetaPista = new System.Windows.Forms.Label();
            this.etiquetaSeccion = new System.Windows.Forms.Label();
            this.panelEscenario = new System.Windows.Forms.Panel();
            this.lienzoVisualizador = new VisualizadorGrafico();
            this.panelTituloVisual = new System.Windows.Forms.Panel();
            this.etiquetaSubtituloVisual = new System.Windows.Forms.Label();
            this.etiquetaTituloVisual = new System.Windows.Forms.Label();
            this.panelPie = new System.Windows.Forms.Panel();
            this.distribucionPie = new System.Windows.Forms.TableLayoutPanel();
            this.etiquetaTiempo = new System.Windows.Forms.Label();
            this.barraProgreso = new System.Windows.Forms.ProgressBar();
            this.controlesReproduccion = new System.Windows.Forms.FlowLayoutPanel();
            this.botonAnterior = new System.Windows.Forms.Button();
            this.botonDetener = new System.Windows.Forms.Button();
            this.botonPausar = new System.Windows.Forms.Button();
            this.botonReproducir = new System.Windows.Forms.Button();
            this.botonSiguiente = new System.Windows.Forms.Button();
            this.etiquetaEstadoSenal = new System.Windows.Forms.Label();
            this.etiquetaVolumen = new System.Windows.Forms.Label();
            this.controlVolumen = new System.Windows.Forms.TrackBar();
            this.etiquetaPorcentajeVolumen = new System.Windows.Forms.Label();
            this.distribucionPrincipal.SuspendLayout();
            this.distribucionContenido.SuspendLayout();
            this.panelCabecera.SuspendLayout();
            this.panelLateral.SuspendLayout();
            this.panelEscenario.SuspendLayout();
            this.panelTituloVisual.SuspendLayout();
            this.panelPie.SuspendLayout();
            this.distribucionPie.SuspendLayout();
            this.controlesReproduccion.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.controlVolumen)).BeginInit();
            this.SuspendLayout();
            // 
            // distribucionPrincipal
            // 
            this.distribucionPrincipal.BackColor = System.Drawing.Color.FromArgb(10, 15, 26);
            this.distribucionPrincipal.ColumnCount = 1;
            this.distribucionPrincipal.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.distribucionPrincipal.Controls.Add(this.panelCabecera, 0, 0);
            this.distribucionPrincipal.Controls.Add(this.distribucionContenido, 0, 1);
            this.distribucionPrincipal.Controls.Add(this.panelPie, 0, 2);
            this.distribucionPrincipal.Dock = System.Windows.Forms.DockStyle.Fill;
            this.distribucionPrincipal.Location = new System.Drawing.Point(0, 0);
            this.distribucionPrincipal.Name = "distribucionPrincipal";
            this.distribucionPrincipal.RowCount = 3;
            this.distribucionPrincipal.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 78F));
            this.distribucionPrincipal.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.distribucionPrincipal.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 126F));
            this.distribucionPrincipal.Size = new System.Drawing.Size(1360, 860);
            this.distribucionPrincipal.TabIndex = 0;
            // 
            // distribucionContenido
            // 
            this.distribucionContenido.ColumnCount = 2;
            this.distribucionContenido.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 305F));
            this.distribucionContenido.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.distribucionContenido.Controls.Add(this.panelLateral, 0, 0);
            this.distribucionContenido.Controls.Add(this.panelEscenario, 1, 0);
            this.distribucionContenido.Dock = System.Windows.Forms.DockStyle.Fill;
            this.distribucionContenido.Location = new System.Drawing.Point(0, 78);
            this.distribucionContenido.Margin = new System.Windows.Forms.Padding(0);
            this.distribucionContenido.Name = "distribucionContenido";
            this.distribucionContenido.RowCount = 1;
            this.distribucionContenido.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.distribucionContenido.Size = new System.Drawing.Size(1360, 656);
            this.distribucionContenido.TabIndex = 1;
            // 
            // panelCabecera
            // 
            this.panelCabecera.BackColor = System.Drawing.Color.FromArgb(17, 24, 39);
            this.panelCabecera.Controls.Add(this.botonTema);
            this.panelCabecera.Controls.Add(this.etiquetaEstado);
            this.panelCabecera.Controls.Add(this.etiquetaSubtitulo);
            this.panelCabecera.Controls.Add(this.etiquetaMarca);
            this.panelCabecera.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelCabecera.Location = new System.Drawing.Point(0, 0);
            this.panelCabecera.Margin = new System.Windows.Forms.Padding(0);
            this.panelCabecera.Name = "panelCabecera";
            this.panelCabecera.Size = new System.Drawing.Size(1360, 78);
            this.panelCabecera.TabIndex = 0;
            // 
            // botonTema
            // 
            this.botonTema.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.botonTema.BackColor = System.Drawing.Color.FromArgb(24, 33, 51);
            this.botonTema.Cursor = System.Windows.Forms.Cursors.Hand;
            this.botonTema.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(44, 58, 78);
            this.botonTema.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(36, 48, 69);
            this.botonTema.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.botonTema.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.botonTema.ForeColor = System.Drawing.Color.FromArgb(235, 241, 249);
            this.botonTema.Location = new System.Drawing.Point(916, 22);
            this.botonTema.Name = "botonTema";
            this.botonTema.Size = new System.Drawing.Size(144, 34);
            this.botonTema.TabIndex = 3;
            this.botonTema.Text = "Tema claro";
            this.botonTema.UseVisualStyleBackColor = false;
            // 
            // etiquetaEstado
            // 
            this.etiquetaEstado.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.etiquetaEstado.AutoSize = false;
            this.etiquetaEstado.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.etiquetaEstado.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaEstado.Location = new System.Drawing.Point(1076, 28);
            this.etiquetaEstado.Name = "etiquetaEstado";
            this.etiquetaEstado.Size = new System.Drawing.Size(260, 22);
            this.etiquetaEstado.TabIndex = 2;
            this.etiquetaEstado.Text = "LISTO PARA REPRODUCIR";
            this.etiquetaEstado.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // etiquetaSubtitulo
            // 
            this.etiquetaSubtitulo.AutoSize = true;
            this.etiquetaSubtitulo.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            this.etiquetaSubtitulo.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaSubtitulo.Location = new System.Drawing.Point(157, 31);
            this.etiquetaSubtitulo.Name = "etiquetaSubtitulo";
            this.etiquetaSubtitulo.Size = new System.Drawing.Size(137, 19);
            this.etiquetaSubtitulo.TabIndex = 1;
            this.etiquetaSubtitulo.Text = "AUDIO  /  VISUAL LAB";
            // 
            // etiquetaMarca
            // 
            this.etiquetaMarca.AutoSize = true;
            this.etiquetaMarca.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.etiquetaMarca.ForeColor = System.Drawing.Color.FromArgb(78, 227, 205);
            this.etiquetaMarca.Location = new System.Drawing.Point(24, 18);
            this.etiquetaMarca.Name = "etiquetaMarca";
            this.etiquetaMarca.Size = new System.Drawing.Size(127, 41);
            this.etiquetaMarca.TabIndex = 0;
            this.etiquetaMarca.Text = "SONORA";
            // 
            // panelLateral
            // 
            this.panelLateral.BackColor = System.Drawing.Color.FromArgb(17, 24, 39);
            this.panelLateral.Controls.Add(this.etiquetaDetalleAnalisis);
            this.panelLateral.Controls.Add(this.etiquetaAnalisis);
            this.panelLateral.Controls.Add(this.selectorPaleta);
            this.panelLateral.Controls.Add(this.etiquetaPaleta);
            this.panelLateral.Controls.Add(this.selectorModo);
            this.panelLateral.Controls.Add(this.etiquetaModo);
            this.panelLateral.Controls.Add(this.botonCarpeta);
            this.panelLateral.Controls.Add(this.botonAbrir);
            this.panelLateral.Controls.Add(this.listaReproduccion);
            this.panelLateral.Controls.Add(this.etiquetaLista);
            this.panelLateral.Controls.Add(this.etiquetaDuracionPista);
            this.panelLateral.Controls.Add(this.etiquetaNombrePista);
            this.panelLateral.Controls.Add(this.etiquetaPista);
            this.panelLateral.Controls.Add(this.etiquetaSeccion);
            this.panelLateral.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelLateral.Location = new System.Drawing.Point(0, 0);
            this.panelLateral.Margin = new System.Windows.Forms.Padding(0);
            this.panelLateral.Name = "panelLateral";
            this.panelLateral.Padding = new System.Windows.Forms.Padding(20);
            this.panelLateral.Size = new System.Drawing.Size(305, 656);
            this.panelLateral.TabIndex = 1;
            // 
            // etiquetaDetalleAnalisis
            // 
            this.etiquetaDetalleAnalisis.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.etiquetaDetalleAnalisis.AutoSize = false;
            this.etiquetaDetalleAnalisis.BackColor = System.Drawing.Color.Transparent;
            this.etiquetaDetalleAnalisis.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.etiquetaDetalleAnalisis.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaDetalleAnalisis.Location = new System.Drawing.Point(20, 540);
            this.etiquetaDetalleAnalisis.Name = "etiquetaDetalleAnalisis";
            this.etiquetaDetalleAnalisis.Size = new System.Drawing.Size(265, 102);
            this.etiquetaDetalleAnalisis.TabIndex = 13;
            this.etiquetaDetalleAnalisis.Text = "FFT radix-2 · 2.048 muestras · 48 bandas\nAlgoritmos gráficos 2D y 3D propios\n\nAtajos: Espacio (Play/Pausa) · T (Tema)\n1–8 (Modos) · P (Paleta) · ←/→ (±5s)";
            // 
            // etiquetaAnalisis
            // 
            this.etiquetaAnalisis.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.etiquetaAnalisis.AutoSize = true;
            this.etiquetaAnalisis.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            this.etiquetaAnalisis.ForeColor = System.Drawing.Color.FromArgb(78, 227, 205);
            this.etiquetaAnalisis.Location = new System.Drawing.Point(20, 518);
            this.etiquetaAnalisis.Name = "etiquetaAnalisis";
            this.etiquetaAnalisis.Size = new System.Drawing.Size(187, 19);
            this.etiquetaAnalisis.TabIndex = 12;
            this.etiquetaAnalisis.Text = "ANÁLISIS EN TIEMPO REAL";
            // 
            // selectorPaleta
            // 
            this.selectorPaleta.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.selectorPaleta.BackColor = System.Drawing.Color.FromArgb(24, 33, 51);
            this.selectorPaleta.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.selectorPaleta.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.selectorPaleta.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.selectorPaleta.ForeColor = System.Drawing.Color.White;
            this.selectorPaleta.FormattingEnabled = true;
            this.selectorPaleta.Items.AddRange(new object[] { "Espectro Neón", "Aurora Boreal", "Atardecer", "Ciberpunk", "Océano", "Fuego", "Prisma Pastel", "Monocromo" });
            this.selectorPaleta.Location = new System.Drawing.Point(20, 476);
            this.selectorPaleta.Name = "selectorPaleta";
            this.selectorPaleta.Size = new System.Drawing.Size(265, 28);
            this.selectorPaleta.TabIndex = 11;
            // 
            // etiquetaPaleta
            // 
            this.etiquetaPaleta.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.etiquetaPaleta.AutoSize = true;
            this.etiquetaPaleta.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            this.etiquetaPaleta.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaPaleta.Location = new System.Drawing.Point(20, 454);
            this.etiquetaPaleta.Name = "etiquetaPaleta";
            this.etiquetaPaleta.Size = new System.Drawing.Size(121, 19);
            this.etiquetaPaleta.TabIndex = 10;
            this.etiquetaPaleta.Text = "PALETA DE COLOR";
            // 
            // selectorModo
            // 
            this.selectorModo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.selectorModo.BackColor = System.Drawing.Color.FromArgb(24, 33, 51);
            this.selectorModo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.selectorModo.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.selectorModo.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.selectorModo.ForeColor = System.Drawing.Color.White;
            this.selectorModo.FormattingEnabled = true;
            this.selectorModo.Items.AddRange(new object[] { "Espectro de frecuencias", "Forma de onda", "Geometría reactiva", "Curva Bézier", "Curva B-Spline", "Recorte gráfico", "Wireframe 3D", "Flood Fill" });
            this.selectorModo.Location = new System.Drawing.Point(20, 414);
            this.selectorModo.Name = "selectorModo";
            this.selectorModo.Size = new System.Drawing.Size(265, 28);
            this.selectorModo.TabIndex = 9;
            // 
            // etiquetaModo
            // 
            this.etiquetaModo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.etiquetaModo.AutoSize = true;
            this.etiquetaModo.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            this.etiquetaModo.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaModo.Location = new System.Drawing.Point(20, 392);
            this.etiquetaModo.Name = "etiquetaModo";
            this.etiquetaModo.Size = new System.Drawing.Size(108, 19);
            this.etiquetaModo.TabIndex = 8;
            this.etiquetaModo.Text = "VISUALIZACIÓN";
            // 
            // botonCarpeta
            // 
            this.botonCarpeta.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.botonCarpeta.BackColor = System.Drawing.Color.FromArgb(24, 33, 51);
            this.botonCarpeta.Cursor = System.Windows.Forms.Cursors.Hand;
            this.botonCarpeta.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(44, 58, 78);
            this.botonCarpeta.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(36, 48, 69);
            this.botonCarpeta.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.botonCarpeta.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.botonCarpeta.ForeColor = System.Drawing.Color.White;
            this.botonCarpeta.Location = new System.Drawing.Point(157, 344);
            this.botonCarpeta.Name = "botonCarpeta";
            this.botonCarpeta.Size = new System.Drawing.Size(128, 34);
            this.botonCarpeta.TabIndex = 7;
            this.botonCarpeta.Text = "Cargar carpeta";
            this.botonCarpeta.UseVisualStyleBackColor = false;
            // 
            // botonAbrir
            // 
            this.botonAbrir.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.botonAbrir.BackColor = System.Drawing.Color.FromArgb(31, 48, 69);
            this.botonAbrir.Cursor = System.Windows.Forms.Cursors.Hand;
            this.botonAbrir.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(53, 78, 103);
            this.botonAbrir.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(38, 60, 82);
            this.botonAbrir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.botonAbrir.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.botonAbrir.ForeColor = System.Drawing.Color.FromArgb(78, 227, 205);
            this.botonAbrir.Location = new System.Drawing.Point(20, 344);
            this.botonAbrir.Name = "botonAbrir";
            this.botonAbrir.Size = new System.Drawing.Size(128, 34);
            this.botonAbrir.TabIndex = 6;
            this.botonAbrir.Text = "+ Agregar pistas";
            this.botonAbrir.UseVisualStyleBackColor = false;
            // 
            // listaReproduccion
            // 
            this.listaReproduccion.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.listaReproduccion.BackColor = System.Drawing.Color.FromArgb(22, 30, 47);
            this.listaReproduccion.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.listaReproduccion.Cursor = System.Windows.Forms.Cursors.Hand;
            this.listaReproduccion.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.listaReproduccion.Font = new System.Drawing.Font("Segoe UI", 8.75F);
            this.listaReproduccion.ForeColor = System.Drawing.Color.White;
            this.listaReproduccion.FormattingEnabled = true;
            this.listaReproduccion.IntegralHeight = false;
            this.listaReproduccion.ItemHeight = 30;
            this.listaReproduccion.Location = new System.Drawing.Point(20, 146);
            this.listaReproduccion.Name = "listaReproduccion";
            this.listaReproduccion.Size = new System.Drawing.Size(265, 188);
            this.listaReproduccion.TabIndex = 5;
            // 
            // etiquetaLista
            // 
            this.etiquetaLista.AutoSize = true;
            this.etiquetaLista.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            this.etiquetaLista.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaLista.Location = new System.Drawing.Point(20, 124);
            this.etiquetaLista.Name = "etiquetaLista";
            this.etiquetaLista.Size = new System.Drawing.Size(156, 19);
            this.etiquetaLista.TabIndex = 4;
            this.etiquetaLista.Text = "LISTA DE REPRODUCCIÓN";
            // 
            // etiquetaDuracionPista
            // 
            this.etiquetaDuracionPista.AutoSize = true;
            this.etiquetaDuracionPista.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.etiquetaDuracionPista.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaDuracionPista.Location = new System.Drawing.Point(20, 96);
            this.etiquetaDuracionPista.Name = "etiquetaDuracionPista";
            this.etiquetaDuracionPista.Size = new System.Drawing.Size(128, 19);
            this.etiquetaDuracionPista.TabIndex = 3;
            this.etiquetaDuracionPista.Text = "MP3 o WAV · listo";
            // 
            // etiquetaNombrePista
            // 
            this.etiquetaNombrePista.AutoEllipsis = true;
            this.etiquetaNombrePista.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.etiquetaNombrePista.ForeColor = System.Drawing.Color.White;
            this.etiquetaNombrePista.Location = new System.Drawing.Point(20, 56);
            this.etiquetaNombrePista.MaximumSize = new System.Drawing.Size(265, 38);
            this.etiquetaNombrePista.Name = "etiquetaNombrePista";
            this.etiquetaNombrePista.Size = new System.Drawing.Size(265, 38);
            this.etiquetaNombrePista.TabIndex = 2;
            this.etiquetaNombrePista.Text = "Ninguna pista cargada";
            // 
            // etiquetaPista
            // 
            this.etiquetaPista.AutoSize = true;
            this.etiquetaPista.Font = new System.Drawing.Font("Segoe UI", 7.75F, System.Drawing.FontStyle.Bold);
            this.etiquetaPista.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaPista.Location = new System.Drawing.Point(20, 36);
            this.etiquetaPista.Name = "etiquetaPista";
            this.etiquetaPista.Size = new System.Drawing.Size(91, 18);
            this.etiquetaPista.TabIndex = 1;
            this.etiquetaPista.Text = "PISTA ACTUAL";
            // 
            // etiquetaSeccion
            // 
            this.etiquetaSeccion.AutoSize = true;
            this.etiquetaSeccion.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            this.etiquetaSeccion.ForeColor = System.Drawing.Color.FromArgb(78, 227, 205);
            this.etiquetaSeccion.Location = new System.Drawing.Point(20, 14);
            this.etiquetaSeccion.Name = "etiquetaSeccion";
            this.etiquetaSeccion.Size = new System.Drawing.Size(116, 19);
            this.etiquetaSeccion.TabIndex = 0;
            this.etiquetaSeccion.Text = "REPRODUCCIÓN";
            // 
            // panelEscenario
            // 
            this.panelEscenario.BackColor = System.Drawing.Color.FromArgb(10, 15, 26);
            this.panelEscenario.Controls.Add(this.lienzoVisualizador);
            this.panelEscenario.Controls.Add(this.panelTituloVisual);
            this.panelEscenario.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelEscenario.Location = new System.Drawing.Point(288, 3);
            this.panelEscenario.Name = "panelEscenario";
            this.panelEscenario.Padding = new System.Windows.Forms.Padding(18, 0, 18, 18);
            this.panelEscenario.Size = new System.Drawing.Size(1069, 650);
            this.panelEscenario.TabIndex = 2;
            // 
            // lienzoVisualizador
            // 
            this.lienzoVisualizador.BackColor = System.Drawing.Color.FromArgb(10, 15, 27);
            this.lienzoVisualizador.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lienzoVisualizador.Location = new System.Drawing.Point(18, 59);
            this.lienzoVisualizador.Name = "lienzoVisualizador";
            this.lienzoVisualizador.Size = new System.Drawing.Size(1033, 573);
            this.lienzoVisualizador.TabIndex = 1;
            // 
            // panelTituloVisual
            // 
            this.panelTituloVisual.Controls.Add(this.etiquetaSubtituloVisual);
            this.panelTituloVisual.Controls.Add(this.etiquetaTituloVisual);
            this.panelTituloVisual.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTituloVisual.Location = new System.Drawing.Point(18, 0);
            this.panelTituloVisual.Name = "panelTituloVisual";
            this.panelTituloVisual.Size = new System.Drawing.Size(1033, 59);
            this.panelTituloVisual.TabIndex = 0;
            // 
            // etiquetaSubtituloVisual
            // 
            this.etiquetaSubtituloVisual.AutoSize = true;
            this.etiquetaSubtituloVisual.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.etiquetaSubtituloVisual.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaSubtituloVisual.Location = new System.Drawing.Point(2, 33);
            this.etiquetaSubtituloVisual.Name = "etiquetaSubtituloVisual";
            this.etiquetaSubtituloVisual.Size = new System.Drawing.Size(365, 20);
            this.etiquetaSubtituloVisual.TabIndex = 1;
            this.etiquetaSubtituloVisual.Text = "Representación gráfica sincronizada con la señal de audio";
            // 
            // etiquetaTituloVisual
            // 
            this.etiquetaTituloVisual.AutoSize = true;
            this.etiquetaTituloVisual.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            this.etiquetaTituloVisual.ForeColor = System.Drawing.Color.White;
            this.etiquetaTituloVisual.Location = new System.Drawing.Point(0, 0);
            this.etiquetaTituloVisual.Name = "etiquetaTituloVisual";
            this.etiquetaTituloVisual.Size = new System.Drawing.Size(186, 35);
            this.etiquetaTituloVisual.TabIndex = 0;
            this.etiquetaTituloVisual.Text = "Estudio visual";
            // 
            // panelPie
            // 
            this.panelPie.BackColor = System.Drawing.Color.FromArgb(17, 24, 39);
            this.panelPie.Controls.Add(this.distribucionPie);
            this.panelPie.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelPie.Location = new System.Drawing.Point(0, 734);
            this.panelPie.Margin = new System.Windows.Forms.Padding(0);
            this.panelPie.Name = "panelPie";
            this.panelPie.Padding = new System.Windows.Forms.Padding(24, 10, 24, 12);
            this.panelPie.Size = new System.Drawing.Size(1360, 126);
            this.panelPie.TabIndex = 2;
            // 
            // distribucionPie
            // 
            this.distribucionPie.ColumnCount = 1;
            this.distribucionPie.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.distribucionPie.Controls.Add(this.etiquetaTiempo, 0, 0);
            this.distribucionPie.Controls.Add(this.barraProgreso, 0, 1);
            this.distribucionPie.Controls.Add(this.controlesReproduccion, 0, 2);
            this.distribucionPie.Dock = System.Windows.Forms.DockStyle.Fill;
            this.distribucionPie.Location = new System.Drawing.Point(24, 10);
            this.distribucionPie.Name = "distribucionPie";
            this.distribucionPie.RowCount = 3;
            this.distribucionPie.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 21F));
            this.distribucionPie.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 14F));
            this.distribucionPie.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.distribucionPie.Size = new System.Drawing.Size(1312, 104);
            this.distribucionPie.TabIndex = 0;
            // 
            // etiquetaTiempo
            // 
            this.etiquetaTiempo.Dock = System.Windows.Forms.DockStyle.Right;
            this.etiquetaTiempo.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.etiquetaTiempo.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaTiempo.Location = new System.Drawing.Point(1145, 0);
            this.etiquetaTiempo.Name = "etiquetaTiempo";
            this.etiquetaTiempo.Size = new System.Drawing.Size(164, 21);
            this.etiquetaTiempo.TabIndex = 0;
            this.etiquetaTiempo.Text = "00:00  /  00:00";
            this.etiquetaTiempo.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // barraProgreso
            // 
            this.barraProgreso.Cursor = System.Windows.Forms.Cursors.Hand;
            this.barraProgreso.Dock = System.Windows.Forms.DockStyle.Fill;
            this.barraProgreso.Location = new System.Drawing.Point(3, 24);
            this.barraProgreso.Maximum = 1000;
            this.barraProgreso.Name = "barraProgreso";
            this.barraProgreso.Size = new System.Drawing.Size(1306, 8);
            this.barraProgreso.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
            this.barraProgreso.TabIndex = 1;
            // 
            // controlesReproduccion
            // 
            this.controlesReproduccion.Controls.Add(this.botonAnterior);
            this.controlesReproduccion.Controls.Add(this.botonDetener);
            this.controlesReproduccion.Controls.Add(this.botonPausar);
            this.controlesReproduccion.Controls.Add(this.botonReproducir);
            this.controlesReproduccion.Controls.Add(this.botonSiguiente);
            this.controlesReproduccion.Controls.Add(this.etiquetaEstadoSenal);
            this.controlesReproduccion.Controls.Add(this.etiquetaVolumen);
            this.controlesReproduccion.Controls.Add(this.controlVolumen);
            this.controlesReproduccion.Controls.Add(this.etiquetaPorcentajeVolumen);
            this.controlesReproduccion.Dock = System.Windows.Forms.DockStyle.Fill;
            this.controlesReproduccion.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
            this.controlesReproduccion.Location = new System.Drawing.Point(3, 38);
            this.controlesReproduccion.Name = "controlesReproduccion";
            this.controlesReproduccion.Padding = new System.Windows.Forms.Padding(0, 5, 0, 0);
            this.controlesReproduccion.Size = new System.Drawing.Size(1306, 63);
            this.controlesReproduccion.TabIndex = 2;
            this.controlesReproduccion.WrapContents = false;
            // 
            // botonAnterior
            // 
            this.botonAnterior.BackColor = System.Drawing.Color.FromArgb(24, 33, 51);
            this.botonAnterior.Cursor = System.Windows.Forms.Cursors.Hand;
            this.botonAnterior.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(44, 58, 78);
            this.botonAnterior.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(36, 48, 69);
            this.botonAnterior.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.botonAnterior.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.botonAnterior.ForeColor = System.Drawing.Color.White;
            this.botonAnterior.Location = new System.Drawing.Point(3, 8);
            this.botonAnterior.Margin = new System.Windows.Forms.Padding(3, 3, 8, 3);
            this.botonAnterior.Name = "botonAnterior";
            this.botonAnterior.Size = new System.Drawing.Size(42, 38);
            this.botonAnterior.TabIndex = 0;
            this.botonAnterior.Text = "|◀";
            this.botonAnterior.UseVisualStyleBackColor = false;
            // 
            // botonDetener
            // 
            this.botonDetener.BackColor = System.Drawing.Color.FromArgb(24, 33, 51);
            this.botonDetener.Cursor = System.Windows.Forms.Cursors.Hand;
            this.botonDetener.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(44, 58, 78);
            this.botonDetener.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(36, 48, 69);
            this.botonDetener.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.botonDetener.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.botonDetener.ForeColor = System.Drawing.Color.White;
            this.botonDetener.Location = new System.Drawing.Point(56, 8);
            this.botonDetener.Margin = new System.Windows.Forms.Padding(3, 3, 8, 3);
            this.botonDetener.Name = "botonDetener";
            this.botonDetener.Size = new System.Drawing.Size(42, 38);
            this.botonDetener.TabIndex = 1;
            this.botonDetener.Text = "■";
            this.botonDetener.UseVisualStyleBackColor = false;
            // 
            // botonPausar
            // 
            this.botonPausar.BackColor = System.Drawing.Color.FromArgb(24, 33, 51);
            this.botonPausar.Cursor = System.Windows.Forms.Cursors.Hand;
            this.botonPausar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(44, 58, 78);
            this.botonPausar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.botonPausar.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.botonPausar.ForeColor = System.Drawing.Color.White;
            this.botonPausar.Location = new System.Drawing.Point(109, 8);
            this.botonPausar.Margin = new System.Windows.Forms.Padding(3, 3, 8, 3);
            this.botonPausar.Name = "botonPausar";
            this.botonPausar.Size = new System.Drawing.Size(42, 38);
            this.botonPausar.TabIndex = 2;
            this.botonPausar.Text = "Ⅱ";
            this.botonPausar.UseVisualStyleBackColor = false;
            // 
            // botonReproducir
            // 
            this.botonReproducir.BackColor = System.Drawing.Color.FromArgb(78, 227, 205);
            this.botonReproducir.Cursor = System.Windows.Forms.Cursors.Hand;
            this.botonReproducir.FlatAppearance.BorderSize = 0;
            this.botonReproducir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.botonReproducir.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.botonReproducir.ForeColor = System.Drawing.Color.FromArgb(8, 24, 30);
            this.botonReproducir.Location = new System.Drawing.Point(162, 8);
            this.botonReproducir.Margin = new System.Windows.Forms.Padding(3, 3, 8, 3);
            this.botonReproducir.Name = "botonReproducir";
            this.botonReproducir.Size = new System.Drawing.Size(48, 38);
            this.botonReproducir.TabIndex = 3;
            this.botonReproducir.Text = "▶";
            this.botonReproducir.UseVisualStyleBackColor = false;
            // 
            // botonSiguiente
            // 
            this.botonSiguiente.BackColor = System.Drawing.Color.FromArgb(24, 33, 51);
            this.botonSiguiente.Cursor = System.Windows.Forms.Cursors.Hand;
            this.botonSiguiente.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(44, 58, 78);
            this.botonSiguiente.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(36, 48, 69);
            this.botonSiguiente.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.botonSiguiente.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.botonSiguiente.ForeColor = System.Drawing.Color.White;
            this.botonSiguiente.Location = new System.Drawing.Point(221, 8);
            this.botonSiguiente.Margin = new System.Windows.Forms.Padding(3, 3, 18, 3);
            this.botonSiguiente.Name = "botonSiguiente";
            this.botonSiguiente.Size = new System.Drawing.Size(42, 38);
            this.botonSiguiente.TabIndex = 4;
            this.botonSiguiente.Text = "▶|";
            this.botonSiguiente.UseVisualStyleBackColor = false;
            // 
            // etiquetaEstadoSenal
            // 
            this.etiquetaEstadoSenal.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            this.etiquetaEstadoSenal.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaEstadoSenal.Location = new System.Drawing.Point(175, 8);
            this.etiquetaEstadoSenal.Margin = new System.Windows.Forms.Padding(0, 3, 18, 3);
            this.etiquetaEstadoSenal.Name = "etiquetaEstadoSenal";
            this.etiquetaEstadoSenal.Size = new System.Drawing.Size(210, 38);
            this.etiquetaEstadoSenal.TabIndex = 3;
            this.etiquetaEstadoSenal.Text = "FFT RADIX-2  ·  TIEMPO REAL";
            this.etiquetaEstadoSenal.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // etiquetaVolumen
            // 
            this.etiquetaVolumen.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            this.etiquetaVolumen.ForeColor = System.Drawing.Color.FromArgb(151, 165, 185);
            this.etiquetaVolumen.Location = new System.Drawing.Point(403, 8);
            this.etiquetaVolumen.Margin = new System.Windows.Forms.Padding(0, 3, 8, 3);
            this.etiquetaVolumen.Name = "etiquetaVolumen";
            this.etiquetaVolumen.Size = new System.Drawing.Size(78, 38);
            this.etiquetaVolumen.TabIndex = 4;
            this.etiquetaVolumen.Text = "VOLUMEN";
            this.etiquetaVolumen.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // controlVolumen
            // 
            this.controlVolumen.BackColor = System.Drawing.Color.FromArgb(17, 24, 39);
            this.controlVolumen.Location = new System.Drawing.Point(492, 8);
            this.controlVolumen.Margin = new System.Windows.Forms.Padding(3, 3, 3, 3);
            this.controlVolumen.Maximum = 100;
            this.controlVolumen.Name = "controlVolumen";
            this.controlVolumen.Size = new System.Drawing.Size(190, 56);
            this.controlVolumen.TabIndex = 5;
            this.controlVolumen.TickStyle = System.Windows.Forms.TickStyle.None;
            this.controlVolumen.Value = 65;
            // 
            // etiquetaPorcentajeVolumen
            // 
            this.etiquetaPorcentajeVolumen.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.etiquetaPorcentajeVolumen.ForeColor = System.Drawing.Color.White;
            this.etiquetaPorcentajeVolumen.Location = new System.Drawing.Point(685, 8);
            this.etiquetaPorcentajeVolumen.Margin = new System.Windows.Forms.Padding(0, 3, 3, 3);
            this.etiquetaPorcentajeVolumen.Name = "etiquetaPorcentajeVolumen";
            this.etiquetaPorcentajeVolumen.Size = new System.Drawing.Size(48, 38);
            this.etiquetaPorcentajeVolumen.TabIndex = 6;
            this.etiquetaPorcentajeVolumen.Text = "65%";
            this.etiquetaPorcentajeVolumen.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // VistaReproductor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(10, 15, 26);
            this.ClientSize = new System.Drawing.Size(1360, 860);
            this.Controls.Add(this.distribucionPrincipal);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.ForeColor = System.Drawing.Color.FromArgb(235, 241, 249);
            this.MinimumSize = new System.Drawing.Size(1100, 760);
            this.Name = "VistaReproductor";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Sonora | Reproductor musical y visualizador";
            this.distribucionPrincipal.ResumeLayout(false);
            this.distribucionContenido.ResumeLayout(false);
            this.panelCabecera.ResumeLayout(false);
            this.panelCabecera.PerformLayout();
            this.panelLateral.ResumeLayout(false);
            this.panelLateral.PerformLayout();
            this.panelEscenario.ResumeLayout(false);
            this.panelTituloVisual.ResumeLayout(false);
            this.panelTituloVisual.PerformLayout();
            this.panelPie.ResumeLayout(false);
            this.distribucionPie.ResumeLayout(false);
            this.controlesReproduccion.ResumeLayout(false);
            this.controlesReproduccion.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.controlVolumen)).EndInit();
            this.ResumeLayout(false);
        }
    }
}
