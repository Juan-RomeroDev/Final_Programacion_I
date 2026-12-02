' =========================================================
' 1. ARRANQUE DEL FORMULARIO LOAD
' =========================================================
Public Class FrmVentas

    Private Sub FrmVentas_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        AbrirConexion()

        ' Ejecutamos la búsqueda por primera vez para llenar la grilla
        FiltrarVentas()

        ' FORZAMOS EL FOCO A LA GRILLA
        Me.dgvVentasRealizadas.Focus()
    End Sub

    ' =========================================================
    ' CELDAS DE LA GRILLA Y SUS FUNCIONES 
    ' =========================================================
    ' Evento único que se dispara cuando escribis en los TextBoxes de búsqueda
    Private Sub TextBoxesBusqueda_TextChanged(sender As Object, e As EventArgs) Handles TxtVentaPorUsuario.TextChanged,
                                                                                  TxtVentaPorRubro.TextChanged,
                                                                                  TxtBuscarVentaPorProducto.TextChanged,
                                                                                  TxtVentaPorCliente.TextChanged,
                                                                                  TxtBuscarVentaPorDetalleVenta.TextChanged,
                                                                                  TxtBuscarVentaPorLocalidad.TextChanged,
                                                                                  TxtBuscarVentaPorFormaPago.TextChanged
        FiltrarVentas()
    End Sub

    ' Evento que se dispara cuando cambias las fechas en los selectores
    Private Sub Fechas_ValueChanged(sender As Object, e As EventArgs) Handles dtpFechaDesde.ValueChanged, dtpFechaHasta.ValueChanged
        FiltrarVentas()
    End Sub

    ' =========================================================
    ' 2. BUSCADORES
    ' =========================================================
    Private Sub FiltrarVentas()
        ' Recoger los valores de cada caja de texto de búsqueda porque sino SQL no sabe donde colocarlos (con Trim para limpiar espacios)
        Dim usuario As String = Me.TxtVentaPorUsuario.Text.Trim()
        Dim rubro As String = Me.TxtVentaPorRubro.Text.Trim()
        Dim producto As String = Me.TxtBuscarVentaPorProducto.Text.Trim()
        Dim cliente As String = Me.TxtVentaPorCliente.Text.Trim()
        Dim detalle As String = Me.TxtBuscarVentaPorDetalleVenta.Text.Trim()
        Dim localidad As String = Me.TxtBuscarVentaPorLocalidad.Text.Trim()
        Dim formaPago As String = Me.TxtBuscarVentaPorFormaPago.Text.Trim()

        ' Extraer las fechas de los DateTimePicker dándoles el formato compatible con SQL (yyyy-MM-dd)
        Dim fechaDesde As String = Me.dtpFechaDesde.Value.ToString("yyyy-MM-dd")
        Dim fechaHasta As String = Me.dtpFechaHasta.Value.ToString("yyyy-MM-dd")

        ' Armar la consulta ejecutando el procedimiento almacenado
        Dim sql As String = "exec spu_buscar_ventas_cruzado '" & usuario & "', '" & rubro & "', '" & producto & "', '" & cliente & "', '" & detalle & "', '" & localidad & "', '" & formaPago & "', '" & fechaDesde & "', '" & fechaHasta & "'"

        Try
            ' Conectar con la base de datos
            Dim adp As New SqlClient.SqlDataAdapter(sql, conexion)
            Dim ds As New DataSet

            ds.Tables.Add("VentasCruzadas")
            adp.Fill(ds.Tables("VentasCruzadas"))

            ' Asignar el resultado a la grilla principal
            Me.dgvVentasRealizadas.DataSource = ds.Tables("VentasCruzadas")

            ' Ajustar las columnas para que ocupen todo el ancho sin scroll horizontal
            Me.dgvVentasRealizadas.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        Catch ex As Exception
            MsgBox("Error al filtrar las ventas: " & ex.Message, MsgBoxStyle.Critical, "Error")
        End Try
    End Sub

    ' =========================================================
    ' 3. BOTONES
    ' =========================================================
    Private Sub BtnAtrasVentas_Click(sender As Object, e As EventArgs) Handles BtnAtrasVentas.Click
        Me.Close()
    End Sub

    'BTN GENERAR COMPROBANTE
    Private Sub BtnGenerarComprobante_Click(sender As Object, e As EventArgs) Handles BtnGenerarComprobante.Click
        ' Validar que haya una fila seleccionada en la grilla de ventas realizadas
        If Me.dgvVentasRealizadas.CurrentRow IsNot Nothing AndAlso Me.dgvVentasRealizadas.CurrentRow.Index >= 0 Then

            ' Extraer el ID de la venta (está en la primera columna, Cells(0))
            wID_Venta = Convert.ToInt32(Me.dgvVentasRealizadas.CurrentRow.Cells(0).Value)

            MsgBox("Se generará el comprobante para la Venta N°: " & wID_Venta, MsgBoxStyle.Information, "Generar Comprobante")

            ' Abrir el formulario de impresión del ticket pasándole la variable global
            Dim frm As New FrmImprimir_ComprobanteTicket()
            frm.ShowDialog()

        Else
            MsgBox("Por favor, seleccione una venta de la lista para generar el comprobante.", MsgBoxStyle.Exclamation, "Sin selección")
        End If
    End Sub

    ' BTN REPORTE POR FECHAS
    Private Sub BtnReportePorFechas_Click(sender As Object, e As EventArgs) Handles BtnReportePorFechas.Click
        ' Extraer las fechas de los selectores con el formato compatible con SQL (yyyy-MM-dd)
        wFechaDesde = Me.dtpFechaDesde.Value.ToString("yyyy-MM-dd")
        wFechaHasta = Me.dtpFechaHasta.Value.ToString("yyyy-MM-dd")

        ' Abrir el formulario de impresión del reporte por fechas 
        Dim frm As New FrmImprimir_ReportePorFechas()
        frm.ShowDialog()
    End Sub

    ' BTN REPORTE POR RUBRO 
    Private Sub BtnReportePorRubro_Click(sender As Object, e As EventArgs) Handles BtnReportePorRubro.Click
        ' Activar la bandera para indicar la busqueda de un rubro para el reporte
        wflag = 6

        ' Abrir el formulario de rubros 
        Dim frmRubros As New FrmRubros()
        frmRubros.ShowDialog()

        ' Verificar si el usuario seleccionó un rubro (wID_Rubro distinto de 0)
        If wID_Rubro <> 0 Then
            ' Abrir el formulario de impresión pasándole el ID global
            Dim frmReporteRubro As New FrmImprimir_ReportePorRubros()
            frmReporteRubro.ShowDialog()
        End If

        ' Resetear las variables de control al finalizar
        wflag = 0
        wID_Rubro = 0
    End Sub
End Class