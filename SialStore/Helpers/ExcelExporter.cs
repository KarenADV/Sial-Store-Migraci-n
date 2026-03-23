using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace SialStore.Helpers
{
    public static class ExcelExporter
    {
        public static void ExportDataGridToExcel(DataGrid dataGrid, string filePath)
        {
            using (SpreadsheetDocument document =
                SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook))
            {
                WorkbookPart workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                WorksheetPart worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                SheetData sheetData = new SheetData();
                worksheetPart.Worksheet = new Worksheet(sheetData);

                Sheets sheets = document.WorkbookPart.Workbook.AppendChild(new Sheets());
                Sheet sheet = new Sheet()
                {
                    Id = document.WorkbookPart.GetIdOfPart(worksheetPart),
                    SheetId = 1,
                    Name = "Exportado"
                };
                sheets.Append(sheet);

                Row headerRow = new Row();

                foreach (var column in dataGrid.Columns)
                {
                    headerRow.Append(CreateTextCell(column.Header?.ToString() ?? ""));
                }

                sheetData.Append(headerRow);

                IEnumerable items = dataGrid.ItemsSource as IEnumerable;
                if (items != null)
                {
                    foreach (var item in items)
                    {
                        Row dataRow = new Row();

                        foreach (var column in dataGrid.Columns)
                        {
                            string cellValue = "";

                            if (column is DataGridBoundColumn boundColumn)
                            {
                                var binding = boundColumn.Binding as System.Windows.Data.Binding;
                                if (binding != null)
                                {
                                    var property = item.GetType().GetProperty(binding.Path.Path);
                                    if (property != null)
                                    {
                                        var value = property.GetValue(item);
                                        cellValue = value != null ? value.ToString() : "";
                                    }
                                }
                            }

                            dataRow.Append(CreateTextCell(cellValue));
                        }

                        sheetData.Append(dataRow);
                    }
                }

                workbookPart.Workbook.Save();
            }
        }

        private static Cell CreateTextCell(string text)
        {
            return new Cell
            {
                DataType = CellValues.String,
                CellValue = new CellValue(text)
            };
        }
    }
}
