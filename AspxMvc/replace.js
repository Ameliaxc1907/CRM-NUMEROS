const fs = require('fs');
let content = fs.readFileSync('Mantenimientos/Clientes.aspx', 'utf8');

// 1. Hide step 4 indicator
content = content.replace(
    '<div class="crm-stage-item commercial-step" role="listitem"><strong>4 Servicios</strong><span>Accesos y contratos</span></div>',
    '<div class="crm-stage-item commercial-step" role="listitem" style="display:none;"><strong>4 Servicios</strong><span>Accesos y contratos</span></div>'
);

// 2. Hide sec-servicios body
content = content.replace(
    '<div id="sec-servicios" class="main-container-modern tw-admin-shell commercial-section commercial-section--services crm-section" data-commercial-section="servicios">',
    '<div id="sec-servicios" class="main-container-modern tw-admin-shell commercial-section commercial-section--services crm-section" data-commercial-section="servicios" style="display:none;">'
);

// 3. Move the ImageButton4 to sec-credenciales where the Next button was
let oldButtons = `<div style="display: flex; justify-content: space-between; padding: 20px; border-top: 1px solid #e2e8f0; margin-top: 20px;">
                                        <a href="javascript:void(0);" class="btn-modern btn-secondary" style="text-decoration: none;" onclick="updateTabs('sec-informacion-general', 1)">&larr; Regresar</a>
                                        <a href="javascript:void(0);" class="btn-modern btn-primary" style="text-decoration: none;" onclick="updateTabs('sec-servicios', 3)">Siguiente &rarr;</a>
                                    </div>`;

let newButtons = `<div class="record-actions-sticky commercial-action-bar crm-action-bar" role="group" aria-label="Acciones finales del cliente" style="display: flex; justify-content: space-between; align-items: center; padding: 20px; border-top: 1px solid #e2e8f0; margin-top: 20px;">
                                        <a href="javascript:void(0);" class="btn-modern btn-secondary" style="text-decoration: none;" onclick="updateTabs('sec-informacion-general', 1)">&larr; Regresar</a>
                                        
                                        <div>
                                            <asp:ImageButton ID="ImageButton4" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="ImageButton4_Click" Width="35px" Style="margin: 0 10px;" CssClass="icon-save-button" AlternateText="Guardar cliente" ToolTip="Guardar cliente" />

                                            <asp:Button ID="btnEliminar" runat="server" CssClass="tw-record-link" OnClick="btnEliminar_Click"
                                                OnClientClick="if (!confirm('Esta seguro?')) return false;" Text="Eliminar" Visible="False" Style="margin: 0 10px;" />

                                            <asp:Button ID="btnLimpiar" runat="server" CausesValidation="False" CssClass="tw-record-link"
                                                OnClick="btnLimpiar_Click" Text="Nuevo" Visible="False" Style="margin: 0 10px;" />
                                        </div>
                                    </div>`;
content = content.replace(oldButtons, newButtons);

// 4. Delete the duplicated save button bar from sec-servicios
let duplicateBar = `                                <div class="record-actions-sticky commercial-action-bar crm-action-bar" role="group" aria-label="Acciones finales del cliente" style="text-align: center; padding: 20px;">
                                    <a href="javascript:void(0);" class="btn-modern btn-secondary" style="text-decoration: none; margin: 0 10px;" onclick="updateTabs('sec-credenciales', 2)">&larr; Regresar</a>
                                    
                                    <asp:ImageButton ID="ImageButton4" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="ImageButton4_Click" Width="35px" Style="margin: 0 10px;" CssClass="icon-save-button" AlternateText="Guardar cliente" ToolTip="Guardar cliente" />

                                    <asp:Button ID="btnEliminar" runat="server" CssClass="tw-record-link" OnClick="btnEliminar_Click"
                                        OnClientClick="if (!confirm('Esta seguro?')) return false;" Text="Eliminar" Visible="False" Style="margin: 0 10px;" />

                                    <asp:Button ID="btnLimpiar" runat="server" CausesValidation="False" CssClass="tw-record-link"
                                        OnClick="btnLimpiar_Click" Text="Nuevo" Visible="False" Style="margin: 0 10px;" />
                                </div>`;
content = content.replace(duplicateBar, '');

fs.writeFileSync('Mantenimientos/Clientes.aspx', content);
console.log('Done!');
