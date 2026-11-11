import openpyxl

wb = openpyxl.load_workbook(r'C:\Users\pract\Documents\SistemaJuridico\cronograma_legal.xlsx', data_only=False)
print("HOJAS:", wb.sheetnames)

for name in wb.sheetnames:
    sheet = wb[name]
    print(f"\n--- HOJA: {name} (max_row={sheet.max_row}, max_column={sheet.max_column}) ---")
    for r in range(1, min(sheet.max_row + 1, 40)):
        row_vals = [str(sheet.cell(r, c).value or '') for c in range(1, min(sheet.max_column + 1, 20))]
        if any(v.strip() for v in row_vals):
            print(f"Fila {r:2d}: {' | '.join(row_vals[:12])}")
