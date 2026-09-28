import re

with open('c:/sistemas/CRM/AspxMvc/AspxMvc.csproj', 'r', encoding='utf-8') as f:
    code = f.read()

# Add to Content
if 'Include="GestionTributaria\\ServicioClienteCRM.aspx"' not in code:
    code = code.replace(
        '<Content Include="GestionTributaria\\Oportunidades.aspx" />',
        '<Content Include="GestionTributaria\\Oportunidades.aspx" />\n    <Content Include="GestionTributaria\\ServicioClienteCRM.aspx" />'
    )

# Add to Compile
if 'Include="GestionTributaria\\ServicioClienteCRM.aspx.cs"' not in code:
    compile_node = '''<Compile Include="GestionTributaria\\Oportunidades.aspx.designer.cs">
      <DependentUpon>Oportunidades.aspx</DependentUpon>
    </Compile>'''
    
    new_compile = '''<Compile Include="GestionTributaria\\Oportunidades.aspx.designer.cs">
      <DependentUpon>Oportunidades.aspx</DependentUpon>
    </Compile>
    <Compile Include="GestionTributaria\\ServicioClienteCRM.aspx.cs">
      <DependentUpon>ServicioClienteCRM.aspx</DependentUpon>
      <SubType>ASPXCodeBehind</SubType>
    </Compile>
    <Compile Include="GestionTributaria\\ServicioClienteCRM.aspx.designer.cs">
      <DependentUpon>ServicioClienteCRM.aspx</DependentUpon>
    </Compile>'''
    
    code = code.replace(compile_node, new_compile)

with open('c:/sistemas/CRM/AspxMvc/AspxMvc.csproj', 'w', encoding='utf-8') as f:
    f.write(code)
