' =========================================================
' 1. ARRANQUE - FrmPOS_Load
' =========================================================

Imports System.Globalization
Public Class FrmPOS

    ' Declara el DataTable del carrito a nivel de clase (fuera de cualquier Sub)
    Private dtCarrito As New DataTable()

    Private Sub FrmPOS_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        AbrirConexion()
        llenarProductos()
        CargarComboFormaPago()

        ' Arranco sin cliente elegido (se busca con el botón)
        wID_Cliente = 0
        wNombre_Cliente = ""

        InicializarCarrito()

        ' Limito las cajas de cantidad para que no se pueda escribir un número gigante
        Me.TxtCantidad.MaxLength = 9
        Me.TxtCantidad_A_Cambiar.MaxLength = 9

        Me.LblFecha.Text = "Fecha: " & DateTime.Now.ToString("dd/MM/yyyy")
        Me.LblUsuario.Text = "Usuario: " & wNombre_UsuarioLogueado
        Me.Lbl_Venta_N.Text = "Venta N°: " & generarIdVenta().ToString()
        Me.LblCantidad.Text = "Cantidad Filas: " & dtCarrito.Rows.Count

        Me.dgvBusquedaProductosPOS.Focus()
    End Sub

    ' =========================================================
    ' 2. VARIABLES Y FUNCION PARA CARRITO 
    ' =========================================================

    ' Define las columnas del carrito (dtCarrito) y lo enlaza a la grilla de abajo. Se ejecuta una vez, en el Load.
    Private Sub InicializarCarrito()
        ' Se crean 6 columnas: ID_PRODUCTO, PRODUCTO, PRECIO, CANTIDAD, STOCK y SUBTOTAL
        dtCarrito.Columns.Add("ID_PRODUCTO", GetType(Integer))
        dtCarrito.Columns.Add("PRODUCTO", GetType(String))
        dtCarrito.Columns.Add("PRECIO", GetType(Decimal))
        dtCarrito.Columns.Add("CANTIDAD", GetType(Integer))
        dtCarrito.Columns.Add("STOCK", GetType(Decimal)) ' Stock disponible (real menos lo cargado), para validar cantidades
        ' El subtotal se calcula solo multiplicando precio por cantidad
        dtCarrito.Columns.Add("SUBTOTAL", GetType(Decimal), "PRECIO * CANTIDAD")

        ' La grilla muestra la tabla: cualquier cambio en dtCarrito se ve al instante
        Me.DgvCarritoProductos.DataSource = dtCarrito
        Me.DgvCarritoProductos.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        ' Sin orden por encabezado, para que la posición (indice) en la grilla coincida con la del DataTable
        For Each columna As DataGridViewColumn In Me.DgvCarritoProductos.Columns
            columna.SortMode = DataGridViewColumnSortMode.NotSortable
        Next
    End Sub




    ' =========================================================
    ' 3. FUNCIONES Mostrar Productos - ID Venta - Limpiar - Forma Pago
    ' =========================================================

    Private Sub llenarProductos()
        ' Llamo al procedimiento almacenado que me devuelve todos los productos
        Dim sql As String = "exec spu_mostrar_productos"
        Dim adp As New SqlClient.SqlDataAdapter(sql, conexion)
        Dim ds As New DataSet

        ' Lleno la tabla temporal
        ds.Tables.Add("BuscarProductos")
        adp.Fill(ds.Tables("BuscarProductos"))

        Dim dtProds As DataTable = ds.Tables("BuscarProductos")

        ' Asigno los datos a la grilla (stock real de la base de datos)
        Me.dgvBusquedaProductosPOS.DataSource = dtProds

        ' Hace que la grilla ocupe todo el ancho sin scroll horizontal
        Me.dgvBusquedaProductosPOS.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        ' FORMATO DE LA GRILLA DEL ORDEN ESTRICTO DE SQL
        ' Tamaño de columnas 
        Me.dgvBusquedaProductosPOS.Columns(0).FillWeight = 40   ' ID_PRODUCTO
        Me.dgvBusquedaProductosPOS.Columns(1).FillWeight = 160  ' DESCRIPCION
        Me.dgvBusquedaProductosPOS.Columns(2).FillWeight = 50   ' PRECIO
        Me.dgvBusquedaProductosPOS.Columns(3).FillWeight = 120  ' STOCK 
        Me.dgvBusquedaProductosPOS.Columns(4).FillWeight = 60   ' ID_RUBRO
        Me.dgvBusquedaProductosPOS.Columns(5).FillWeight = 100  ' DESCRIPCION_RUBRO

        ' Alineación de columnas
        Me.dgvBusquedaProductosPOS.Columns(0).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter ' ID_PRODUCTO
        Me.dgvBusquedaProductosPOS.Columns(1).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter ' DESCRIPCION
        Me.dgvBusquedaProductosPOS.Columns(2).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter ' PRECIO
        Me.dgvBusquedaProductosPOS.Columns(3).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter ' STOCK 
        Me.dgvBusquedaProductosPOS.Columns(4).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter ' ID_RUBRO
        Me.dgvBusquedaProductosPOS.Columns(5).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter ' DESCRIPCION_RUBRO

    End Sub

    ' =========================================================
    ' Procedimiento 2 FUNCIÓN PARA GENERAR + 1 ID DE VENTA (DEBE SER FUNCTION, NO SUB)
    ' =========================================================
    Private Function generarIdVenta() As Integer
        Dim idVenta As Integer = 1
        Try
            AbrirConexion()
            cmd.CommandText = "exec spu_generar_id_venta"

            Dim nuevoID As Object = cmd.ExecuteScalar()

            If nuevoID IsNot Nothing AndAlso Not IsDBNull(nuevoID) Then
                idVenta = Convert.ToInt32(nuevoID)
            End If

        Catch ex As Exception
            MsgBox("Error al generar ID: " & ex.Message, MsgBoxStyle.Critical, "Error")
        End Try

        Return idVenta ' <--- Esto es lo que devuelve el número hacia afuera
    End Function

    ' =========================================================
    ' Procedimiento 3: LimpiarCarritoYLabels
    ' =========================================================
    Private Sub LimpiarCarritoYLabels()
        dtCarrito.Clear()  ' Borra todas las filas en memoria, conservando las columnas

        ' Limpia el cliente elegido para la próxima venta
        Me.TxtClienteSeleccionado.Text = ""
        wID_Cliente = 0
        wNombre_Cliente = ""

        Me.LblSubtotal.Text = "$ 0,00"
        Me.LblTotal.Text = "$ 0,00"
        Me.LblCantidad.Text = "Cantidad: 0"

        ' Genera el próximo N° de venta
        Me.Lbl_Venta_N.Text = "Venta N°: " & generarIdVenta().ToString()

        llenarProductos()
    End Sub

    ' =========================================================
    ' Procedimiento 4: COMBO BOX FUNCION FORMA PAGO
    ' =========================================================
    Private Sub CargarComboFormaPago()
        ' Cargar Formas de Pago
        Dim adpFP As New SqlClient.SqlDataAdapter("exec spu_mostrar_forma_pago", conexion)
        Dim dsFP As New DataSet
        dsFP.Tables.Add("FormaPago")
        adpFP.Fill(dsFP.Tables("FormaPago"))

        ' Suponiendo que tu ComboBox de pago se llama ComboBoxFormaPago
        Me.CB_FormaPago.DataSource = dsFP.Tables("FormaPago")
        Me.CB_FormaPago.DisplayMember = "DESCRIPCION_FORMA_PAGO"
        Me.CB_FormaPago.ValueMember = "id_forma_pago"
    End Sub


    ' =========================================================
    ' 4. CONVERSION DE VARIABLES PARA INSERTAR EN EL CARRITO 
    ' =========================================================

    Private Sub dgvBusquedaProductosPOS_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvBusquedaProductosPOS.CellDoubleClick
        If e.RowIndex >= 0 Then
            ' Extraemos los datos de la fila seleccionada arriba (la grilla de productos/catalogo) y los convertimos a los tipos correctos
            Dim idProducto As Integer = Convert.ToInt32(Me.dgvBusquedaProductosPOS.Rows(e.RowIndex).Cells(0).Value)
            Dim descripcion As String = Me.dgvBusquedaProductosPOS.Rows(e.RowIndex).Cells(1).Value.ToString()
            Dim precio As Decimal = Convert.ToDecimal(Me.dgvBusquedaProductosPOS.Rows(e.RowIndex).Cells(2).Value)
            Dim stock As Decimal = Convert.ToDecimal(Me.dgvBusquedaProductosPOS.Rows(e.RowIndex).Cells(3).Value) ' Stock real de la base de datos

            ' ¿Hay Stock? Validación rápida de stock general si el stock es menor o igual 0 Atencion
            If stock <= 0 Then
                MsgBox("Atención: El producto seleccionado no cuenta con stock disponible.", MsgBoxStyle.Exclamation, "Sin Stock")
                Exit Sub
            End If

            ' Leer la cantidad escrita en el TextBox (si está vacío o no es número, por defecto se asigna 1)
            Dim cantidad As Integer = 1
            If Me.TxtCantidad.Text.Trim() <> "" AndAlso IsNumeric(Me.TxtCantidad.Text.Trim()) Then
                cantidad = Convert.ToInt32(Me.TxtCantidad.Text.Trim()) ' Trim Saca espacios de los costados
            End If

            ' Validar que la cantidad sea mayor a 0 sino Atencion
            If cantidad <= 0 Then
                MsgBox("La cantidad ingresada debe ser mayor a 0.", MsgBoxStyle.Exclamation, "Dato inválido")
                Exit Sub
            End If

            ' Buscar si el producto ya está en el carrito para no duplicar el renglón
            Dim filaExistente As DataRow = Nothing
            For Each fila As DataRow In dtCarrito.Rows
                If Convert.ToInt32(fila("ID_PRODUCTO")) = idProducto Then
                    filaExistente = fila
                    Exit For
                End If
            Next

            ' Arriba se ve el stock real (data grid, Catalogo Productos); si el producto ya está en el carrito,
            ' se resta y muestra el stock real nuevo, osea la resta del stock de arriba con el de abajo (stock - cantidad)
            Dim stockDisponible As Decimal = stock
            If filaExistente IsNot Nothing Then
                stockDisponible = Convert.ToDecimal(filaExistente("STOCK"))
            End If

            ' Validar que la cantidad ingresada no supere el stock disponible
            If cantidad > stockDisponible Then
                MsgBox("Atención: La cantidad ingresada (" & cantidad & ") supera el stock disponible (" & stockDisponible & ").", MsgBoxStyle.Exclamation, "Stock Insuficiente")
                Exit Sub
            End If

            ' Si ya está el renglon, se suma la cantidad y se descuenta el stock; si no, se agrega con el disponible
            If filaExistente IsNot Nothing Then
                filaExistente("CANTIDAD") = Convert.ToInt32(filaExistente("CANTIDAD")) + cantidad
                filaExistente("STOCK") = Convert.ToDecimal(filaExistente("STOCK")) - cantidad
            Else
                dtCarrito.Rows.Add(idProducto, descripcion, precio, cantidad, stock - cantidad)
            End If

            ' Recalcular los totales generales
            CalcularTotales()
            Me.TxtBuscarProducto.Clear()

            ' Se Resetea la caja de cantidad a 1 y devuelvo el foco para seguir vendiendo rápido
            Me.TxtCantidad.Text = "1"
            Me.TxtCantidad.Focus()
            Me.TxtCantidad.SelectAll()
        End If
    End Sub

    ' =========================================================
    ' Procedimiento 2: Click en el carrito 
    ' =========================================================
    Private Sub DgvCarritoProductos_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DgvCarritoProductos.CellClick
        ' Validar que haya hecho clic en una fila válida y no en el encabezado
        If e.RowIndex >= 0 Then
            ' Leer la celda CANTIDAD del renglón clickeado (por nombre, porque la grilla toma las columnas de dtCarrito) 
            ' y se pasa a texto para ponerla en la caja
            Dim cantidadActual As String = Me.DgvCarritoProductos.Rows(e.RowIndex).Cells("CANTIDAD").Value.ToString()

            ' Asignar la cantidad al TextBox de cambio
            Me.TxtCantidad_A_Cambiar.Text = cantidadActual
        End If
    End Sub

    ' =========================================================
    ' 5. SOLO NÚMEROS EN LAS CAJAS DE CANTIDAD
    ' =========================================================

    ' Filtra el teclado en las dos cajas de cantidad: solo deja pasar dígitos y Backspace.
    Private Sub SoloNumerosEnCantidad(sender As Object, e As KeyPressEventArgs) Handles TxtCantidad.KeyPress, TxtCantidad_A_Cambiar.KeyPress
        ' Si no es dígito ni Backspace, se descarta la tecla
        If Not Char.IsDigit(e.KeyChar) AndAlso e.KeyChar <> ControlChars.Back Then
            e.Handled = True
        End If
    End Sub

    ' =========================================================
    ' 6. AGREGAR PRODUCTO AL CARRITO CON LA TECLA ENTER
    ' =========================================================
    ' Misma lógica que el doble clic (bloque 4), pero con el teclado.
    Private Sub dgvBusquedaProductosPOS_KeyDown(sender As Object, e As KeyEventArgs) Handles dgvBusquedaProductosPOS.KeyDown
        ' Verificamos si se presionó la tecla Enter
        If e.KeyCode = Keys.Enter Then
            ' Evitar el sonido predeterminado de Windows y el salto de línea de la grilla
            e.SuppressKeyPress = True

            ' Validar que haya una fila seleccionada
            If Me.dgvBusquedaProductosPOS.CurrentRow IsNot Nothing AndAlso Me.dgvBusquedaProductosPOS.CurrentRow.Index >= 0 Then
                Dim rowIndex As Integer = Me.dgvBusquedaProductosPOS.CurrentRow.Index

                ' Extraer los datos de la fila seleccionada
                Dim idProducto As Integer = Convert.ToInt32(Me.dgvBusquedaProductosPOS.Rows(rowIndex).Cells(0).Value)
                Dim descripcion As String = Me.dgvBusquedaProductosPOS.Rows(rowIndex).Cells(1).Value.ToString()
                Dim precio As Decimal = Convert.ToDecimal(Me.dgvBusquedaProductosPOS.Rows(rowIndex).Cells(2).Value)
                Dim stock As Decimal = Convert.ToDecimal(Me.dgvBusquedaProductosPOS.Rows(rowIndex).Cells(3).Value)

                ' Validar rápida de stock general
                If stock <= 0 Then
                    MsgBox("Atención: El producto seleccionado no cuenta con stock disponible.", MsgBoxStyle.Exclamation, "Sin Stock")
                    Exit Sub
                End If

                ' Leer la cantidad escrita en el TextBox (si está vacío o no es número, por defecto asignamos 1)
                Dim cantidad As Integer = 1
                If Me.TxtCantidad.Text.Trim() <> "" AndAlso IsNumeric(Me.TxtCantidad.Text.Trim()) Then
                    cantidad = Convert.ToInt32(Me.TxtCantidad.Text.Trim())
                End If

                ' Validar que la cantidad sea mayor a 0
                If cantidad <= 0 Then
                    MsgBox("La cantidad ingresada debe ser mayor a 0.", MsgBoxStyle.Exclamation, "Dato inválido")
                    Exit Sub
                End If

                ' Busco si el producto ya está en el carrito para no duplicar el renglón
                Dim filaExistente As DataRow = Nothing
                For Each fila As DataRow In dtCarrito.Rows
                    If Convert.ToInt32(fila("ID_PRODUCTO")) = idProducto Then
                        filaExistente = fila
                        Exit For
                    End If
                Next

                ' Arriba se ve el stock real; si el producto ya está en el carrito,
                ' el disponible es lo que quedó guardado en su renglón
                Dim stockDisponible As Decimal = stock
                If filaExistente IsNot Nothing Then
                    stockDisponible = Convert.ToDecimal(filaExistente("STOCK"))
                End If

                ' Validar que la cantidad ingresada no supere el stock disponible
                If cantidad > stockDisponible Then
                    MsgBox("Atención: La cantidad ingresada (" & cantidad & ") supera el stock disponible (" & stockDisponible & ").", MsgBoxStyle.Exclamation, "Stock Insuficiente")
                    Exit Sub
                End If

                ' Si ya está, sumo la cantidad y descuento su stock; si no, lo agrego con el disponible
                If filaExistente IsNot Nothing Then
                    filaExistente("CANTIDAD") = Convert.ToInt32(filaExistente("CANTIDAD")) + cantidad
                    filaExistente("STOCK") = Convert.ToDecimal(filaExistente("STOCK")) - cantidad
                Else
                    dtCarrito.Rows.Add(idProducto, descripcion, precio, cantidad, stock - cantidad)
                End If

                ' Recalcular los totales generales 
                CalcularTotales()
                Me.TxtBuscarProducto.Clear()

                ' Al refrescar la grilla se pierde la selección, entonces se vuelve a marcar el producto agregado
                For Each filaGrid As DataGridViewRow In Me.dgvBusquedaProductosPOS.Rows
                    If Convert.ToInt32(filaGrid.Cells(0).Value) = idProducto Then
                        Me.dgvBusquedaProductosPOS.CurrentCell = filaGrid.Cells(0)
                        Exit For
                    End If
                Next

                ' Resetear la caja de cantidad a 1 y devolver el foco para seguir buscando y vendiendo rápido
                Me.TxtCantidad.Text = "1"
                Me.TxtCantidad.SelectAll()
            End If
        End If
    End Sub

    ' =========================================================
    ' Procedimiento 2: CALCULAR TOTAL DEL CARRITO 
    ' =========================================================
    Private Sub CalcularTotales()
        Dim subtotalGeneral As Decimal = 0

        ' Sumo el subtotal de cada renglón presente en el carrito
        For Each fila As DataRow In dtCarrito.Rows
            If Not IsDBNull(fila("SUBTOTAL")) Then
                subtotalGeneral += Convert.ToDecimal(fila("SUBTOTAL"))
            End If
        Next

        ' Reservado para un recargo o descuento (todavía no se usa, vale 0)
        Dim recargoODescuento As Decimal = 0
        Dim totalFinal As Decimal = subtotalGeneral + recargoODescuento

        ' MOSTRAR EN LOS LABELS
        ' Asigno cada valor de forma independiente a su respectiva etiqueta
        Me.LblSubtotal.Text = "$ " & subtotalGeneral.ToString("N2")
        Me.LblTotal.Text = "$ " & totalFinal.ToString("N2")

        ' Actualizo la cantidad de renglones en el carrito
        Me.LblCantidad.Text = "Cantidad Filas: " & dtCarrito.Rows.Count.ToString()
    End Sub

    ' =========================================================
    ' 7. BOTONES
    ' =========================================================
    Private Sub BtnAtrasPOS_Click(sender As Object, e As EventArgs) Handles BtnAtrasPOS.Click
        Me.Close()
    End Sub

    ' =========================================================
    ' Procedimiento 2: BTN Finalizar Venta
    ' =========================================================
    Private Sub BtnFinalizarVenta_Click(sender As Object, e As EventArgs) Handles BtnFinalizarVenta.Click
        ' Validaciones previas donde son tres controles seguidos. Si falla uno, avisa y Exit Sub corta antes de tocar la base.
        ' Valida que haya al menos una fila en el carrito
        If dtCarrito.Rows.Count = 0 Then
            MsgBox("El carrito está vacío. Agregue productos antes de finalizar la venta.", MsgBoxStyle.Exclamation, "Carrito Vacío")
            Exit Sub
        End If

        ' Valida que se haya elegido cliente (wID_Cliente <> 0) y forma de pago
        If wID_Cliente = 0 OrElse Me.CB_FormaPago.SelectedValue Is Nothing Then
            MsgBox("Debe seleccionar un cliente y una forma de pago.", MsgBoxStyle.Exclamation, "Datos incompletos")
            Exit Sub
        End If

        ' Valida que haya un usuario logueado (wID_UsuarioLogueado <> 0)
        If wID_UsuarioLogueado = 0 Then
            MsgBox("No hay una sesión de usuario activa. Cierre el sistema y vuelva a iniciar sesión antes de registrar la venta.", MsgBoxStyle.Exclamation, "Sesión no iniciada")
            Exit Sub
        End If

        Try
            AbrirConexion()

            ' Obtener el ID de Venta Nuevo
            Dim idVenta As Integer = generarIdVenta()

            ' Calcula el total general del carrito
            Dim totalVenta As Decimal = 0
            For Each fila As DataRow In dtCarrito.Rows
                totalVenta += Convert.ToDecimal(fila("SUBTOTAL"))
            Next

            ' Obtiene los IDs seleccionados en los combos y usuario actual
            Dim idCliente As Integer = wID_Cliente
            Dim idFormaPago As Integer = Convert.ToInt32(Me.CB_FormaPago.SelectedValue)
            Dim idUsuario As Integer = wID_UsuarioLogueado

            ' Ejecuta el alta de la cabecera de venta
            Dim sqlVenta As String = "exec spu_alta_ventas " & idVenta & ", " & idFormaPago & ", " & idCliente & ", " & idUsuario & ", " & totalVenta.ToString(System.Globalization.CultureInfo.InvariantCulture)
            cmd.CommandText = sqlVenta
            cmd.ExecuteNonQuery()

            ' Recorre el carrito para dar de alta cada renglón en detalle_venta
            Dim idFila As Integer = 1
            For Each fila As DataRow In dtCarrito.Rows
                Dim idProducto As Integer = Convert.ToInt32(fila("ID_PRODUCTO"))
                Dim precio As Decimal = Convert.ToDecimal(fila("PRECIO"))
                Dim cantidad As Decimal = Convert.ToDecimal(fila("CANTIDAD"))
                Dim precioR As Decimal = precio * cantidad ' Precio renglón

                ' VALIDACION DE NUMEROS
                ' Usa los puntos en el formato decimal por seguridad en SQL
                Dim pStr As String = precio.ToString(System.Globalization.CultureInfo.InvariantCulture)
                Dim cantStr As String = cantidad.ToString(System.Globalization.CultureInfo.InvariantCulture)
                Dim prStr As String = precioR.ToString(System.Globalization.CultureInfo.InvariantCulture)

                Dim sqlDetalle As String = "exec spu_alta_detalle_venta " & idVenta & ", " & idProducto & ", " & idFila & ", " & pStr & ", " & cantStr & ", " & prStr
                cmd.CommandText = sqlDetalle
                cmd.ExecuteNonQuery()

                idFila += 1
            Next

            MsgBox("¡Venta registrada con éxito! Nro de Venta: " & idVenta, MsgBoxStyle.Information, "Éxito")

            ' =========================================================
            ' PREGUNTAR SI DESEA IMPRIMIR EL COMPROBANTE
            ' =========================================================
            Dim respuesta As MsgBoxResult
            respuesta = MsgBox("¿Desea imprimir el ticket comprobante de esta venta?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Imprimir Comprobante")

            ' Si la respuesta es si
            If respuesta = MsgBoxResult.Yes Then
                ' Guardamos el ID en la variable global para que el ticket lo lea
                wID_Venta = idVenta

                ' Abrimos el formulario de impresión del ticket
                Dim frm As New FrmImprimir_ComprobanteTicket()
                frm.ShowDialog()
            End If

            ' Se limpia el carrito y actualiza la pantalla
            LimpiarCarritoYLabels()
            llenarProductos() ' Recarga el stock actualizado en la grilla superior

        Catch ex As Exception
            MsgBox("Error al registrar la venta: " & ex.Message, MsgBoxStyle.Critical, "Error")
        End Try
    End Sub

    ' =========================================================
    ' Procedimiento 3: BTN CANCELAR VENTA - Cancelar Venta 
    ' =========================================================
    Private Sub BtnCancelarVenta_Click(sender As Object, e As EventArgs) Handles BtnCancelarVenta.Click
        ' Si el carrito está vacío, no hay nada que cancelar
        If dtCarrito.Rows.Count = 0 Then
            MsgBox("No hay ninguna venta en curso para cancelar.", MsgBoxStyle.Exclamation, "Carrito Vacío")
            Exit Sub
        End If

        ' Pregunto al usuario si está seguro (mismo patrón que bajaClientes)
        Dim respuesta As DialogResult
        respuesta = MsgBox("¿Está seguro que desea CANCELAR la venta actual?" & vbCrLf & "Se eliminarán todos los productos del carrito.",
                           MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirmar Cancelación")

        ' Si el usuario dijo que SÍ, vacio todo
        If respuesta = DialogResult.Yes Then
            LimpiarCarritoYLabels()
            MsgBox("Venta cancelada correctamente.", MsgBoxStyle.Information, "Cancelado")
        End If
    End Sub

    ' =========================================================
    ' Procedimiento 4: BTN QUITAR RENGLÓN - Elimina la fila seleccionada del carrito
    ' =========================================================
    Private Sub BtnQuitarRenglon_Click(sender As Object, e As EventArgs) Handles BtnQuitarRenglon.Click
        ' Si el carrito está vacío, no hay renglones que quitar
        If dtCarrito.Rows.Count = 0 Then
            MsgBox("El carrito está vacío. No hay renglones para quitar.", MsgBoxStyle.Exclamation, "Carrito Vacío")
            Exit Sub
        End If

        ' Si no hay fila seleccionada en la grilla del carrito - Aviso
        If Me.DgvCarritoProductos.CurrentRow Is Nothing Then
            MsgBox("Debe seleccionar un renglón del carrito para quitar.", MsgBoxStyle.Exclamation, "Sin selección")
            Exit Sub
        End If

        ' Obtiene el índice de la fila seleccionada
        Dim indice As Integer = Me.DgvCarritoProductos.CurrentRow.Index

        ' Se Elimina la fila del DataTable 
        dtCarrito.Rows(indice).Delete() ' Marca la fila como borrada
        dtCarrito.AcceptChanges()  ' Confirma el borrado 

        ' La cantidad que quedó en la caja era del renglón borrado, y ahora se borra para no confundir 
        Me.TxtCantidad_A_Cambiar.Clear()

        ' Recalculamos el total
        CalcularTotales()
        llenarProductos()
    End Sub

    ' =========================================================
    ' Procedimiento 5: BTN BUSCAR CLIENTE - Abre Clientes en modo selección y trae el elegido
    ' =========================================================
    Private Sub BtnBuscarCliente_Click(sender As Object, e As EventArgs) Handles BtnBuscarCliente.Click
        ' Se Limpia lo que haya quedado de una búsqueda anterior
        wID_Cliente = 0
        wNombre_Cliente = ""

        ' Le aviso a Clientes que lo abro para elegir
        wflag = 4
        ' Abro el formulario de clientes
        Dim frm As New FrmClientes()
        frm.ShowDialog()

        ' Si volvió con un cliente elegido, se muestro en la caja
        If wID_Cliente <> 0 Then
            Me.TxtClienteSeleccionado.Text = wNombre_Cliente
        End If

        ' Reset de la variable de control
        wflag = 0
    End Sub

    ' BUSCAR CLIENTE CON ENTER EN LA CAJA DEL CLIENTE
    Private Sub TxtClienteSeleccionado_KeyDown(sender As Object, e As KeyEventArgs) Handles TxtClienteSeleccionado.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True

            ' Se limpia lo que haya quedado de una búsqueda anterior
            wID_Cliente = 0
            wNombre_Cliente = ""

            ' Le aviso a Clientes que lo abro para elegir
            wflag = 4
            ' Abro el formulario de clientes
            Dim frm As New FrmClientes()
            frm.ShowDialog()

            ' Si volvió con un cliente elegido, se muestra en la caja
            If wID_Cliente <> 0 Then
                Me.TxtClienteSeleccionado.Text = wNombre_Cliente
            End If

            ' Reset de la variable de control
            wflag = 0
        End If
    End Sub

    ' =========================================================
    ' 8. BUSCAR TXT PRODUCTO 
    ' =========================================================
    Private Sub TxtBuscarProducto_TextChanged(sender As Object, e As EventArgs) Handles TxtBuscarProducto.TextChanged
        Dim descpBuscado As String = Me.TxtBuscarProducto.Text.Trim()

        ' Si borra el texto y queda vacío, mostramos la lista completa
        If descpBuscado = "" Then
            llenarProductos()
            Exit Sub
        End If

        ' Consulta llamando al procedimiento almacenado
        Dim sql As String = "exec spu_buscar_producto_X_producto '" & descpBuscado & "'"

        Try
            Dim adp As New SqlClient.SqlDataAdapter(sql, conexion)
            Dim ds As New DataSet

            ds.Tables.Add("ProductosFiltrados")
            adp.Fill(ds.Tables("ProductosFiltrados"))

            ' Muestro el resultado filtrado. El formato de columnas se define una sola vez en llenarProductos():
            ' como este SP devuelve las mismas columnas, la grilla lo conserva y no hace falta repetirlo acá
            Me.dgvBusquedaProductosPOS.DataSource = ds.Tables("ProductosFiltrados")


        Catch ex As Exception
            MsgBox("Error al buscar: " & ex.Message, MsgBoxStyle.Critical, "Error")
        End Try
    End Sub

    ' =========================================================
    ' PROCEDIMIENTO 2: cambiar cantidad con enter 
    ' =========================================================

    Private Sub TxtCantidad_A_Cambiar_KeyDown(sender As Object, e As KeyEventArgs) Handles TxtCantidad_A_Cambiar.KeyDown
        ' KeyDown se dispara con cualquier tecla, así que primero se pregunta si fue Enter.
        If e.KeyCode = Keys.Enter Then
            ' SuppressKeyPress = True evita el sonido de Windows.
            e.SuppressKeyPress = True

            ' Valida si el carrito tiene filas 
            If dtCarrito.Rows.Count = 0 Then
                MsgBox("El carrito está vacío.", MsgBoxStyle.Exclamation, "Carrito Vacío")
                Exit Sub
            End If

            ' Valida si hay una fila seleccionada en el carrito 
            If Me.DgvCarritoProductos.CurrentRow Is Nothing Then
                MsgBox("Debe seleccionar un producto del carrito para modificar su cantidad.", MsgBoxStyle.Exclamation, "Sin selección")
                Exit Sub
            End If

            ' Valida que el texto sea un entero valido y mayor a 0
            Dim nuevaCantidad As Integer
            If Not Integer.TryParse(Me.TxtCantidad_A_Cambiar.Text.Trim(), nuevaCantidad) OrElse nuevaCantidad <= 0 Then
                MsgBox("Por favor, ingrese una cantidad entera válida mayor a 0.", MsgBoxStyle.Exclamation, "Dato inválido")
                Exit Sub
            End If

            ' Busco la fila seleccionada y calculo el máximo permitido 
            Try
                ' indice es la posición de la fila seleccionada en la grilla, y dtCarrito.Rows(indice) toma esa misma posición del DataTable.
                Dim indice As Integer = Me.DgvCarritoProductos.CurrentRow.Index
                Dim filaCarrito As DataRow = dtCarrito.Rows(indice)
                ' El STOCK del renglón es el disponible; sumándole la cantidad actual se obtiene el stock real
                Dim cantidadAnterior As Integer = Convert.ToInt32(filaCarrito("CANTIDAD"))
                Dim stockMaximo As Decimal = Convert.ToDecimal(filaCarrito("STOCK")) + cantidadAnterior

                ' Valida que la nueva cantidad no supere el stock real, avisa cuál es el máximo y corta.
                If nuevaCantidad > stockMaximo Then
                    MsgBox("Atención: El máximo para este producto es " & stockMaximo & ".", MsgBoxStyle.Exclamation, "Stock Insuficiente")
                    Exit Sub
                End If

                ' Actualizar la cantidad y el stock disponible del renglón
                filaCarrito("CANTIDAD") = nuevaCantidad
                filaCarrito("STOCK") = stockMaximo - nuevaCantidad

                ' Recalcular totales y actualizar el stock de la grilla superior
                CalcularTotales()
                llenarProductos()

                Me.TxtCantidad_A_Cambiar.Clear()
                MsgBox("Cantidad actualizada correctamente.", MsgBoxStyle.Information, "Éxito")

            Catch ex As Exception
                MsgBox("Error al modificar la cantidad: " & ex.Message, MsgBoxStyle.Critical, "Error")
            End Try
        End If
    End Sub

End Class