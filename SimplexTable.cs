using System;

namespace SimplexMethodSolver
{
    public class SimplexTable
    {
        public double[,] Table { get; set; }
        public string[] Headers { get; set; }
        public string[] BasisVariables { get; set; }
        public double[] CbColumn { get; set; }
        public int IterationNumber { get; set; }
        public string Description { get; set; }
        public bool IsOptimal { get; set; }
        public bool IsUnbounded { get; set; }
        public double ObjectiveValue { get; set; }
        public int PivotRow { get; set; } = -1;
        public int PivotColumn { get; set; } = -1;

        public SimplexTable(int rows, int cols)
        {
            Table = new double[rows, cols];
            BasisVariables = new string[rows];
            CbColumn = new double[rows];
        }

        public SimplexTable(double[,] table, string[] headers, string[] basisVariables, double[] cbColumn)
        {
            Table = table;
            Headers = headers;
            BasisVariables = basisVariables;
            CbColumn = cbColumn;
        }

        public void AddConstraintRow(double[] constraint, string basisVariable)
        {
            int rows = Table.GetLength(0);
            int cols = Table.GetLength(1);

            // New table with one extra row and one extra column
            var newTableData = new double[rows + 1, cols + 1];
            var newBasisVariables = new string[rows + 1];
            var newCbColumn = new double[rows + 1];

            // Update headers first
            var newHeaders = Headers.ToList();
            int slackVarCount = newHeaders.Count(h => h.StartsWith("s") || h.StartsWith("g"));
            newHeaders.Add($"{basisVariable}");
            Headers = newHeaders.ToArray();

            // Copy existing table, inserting a new column for the new slack variable
            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    newTableData[i, j] = Table[i, j];
                }
            }

            // Move objective row down
            for (int j = 0; j < cols; j++)
            {
                newTableData[rows, j] = Table[rows - 1, j];
            }
            newBasisVariables[rows] = BasisVariables[rows-1];
            newCbColumn[rows] = CbColumn[rows-1];

            // Add the new constraint row
            int newRowIndex = rows - 1;
            for (int j = 0; j < constraint.Length; j++)
            {
                newTableData[newRowIndex, j] = constraint[j];
            }
            newTableData[newRowIndex, cols] = 1; // Slack variable for the cut
            newBasisVariables[newRowIndex] = basisVariable;
            newCbColumn[newRowIndex] = 0;

            Table = newTableData;
            BasisVariables = newBasisVariables;
            CbColumn = newCbColumn;
        }

        public SimplexTable Clone()
        {
            var clone = new SimplexTable(Table.GetLength(0), Table.GetLength(1))
            {
                IterationNumber = this.IterationNumber,
                Description = this.Description,
                IsOptimal = this.IsOptimal,
                IsUnbounded = this.IsUnbounded,
                ObjectiveValue = this.ObjectiveValue,
                PivotRow = this.PivotRow,
                PivotColumn = this.PivotColumn
            };

            Array.Copy(this.Table, clone.Table, this.Table.Length);
            if (this.Headers != null)
            {
                clone.Headers = new string[this.Headers.Length];
                Array.Copy(this.Headers, clone.Headers, this.Headers.Length);
            }
            Array.Copy(this.BasisVariables, clone.BasisVariables, this.BasisVariables.Length);
            Array.Copy(this.CbColumn, clone.CbColumn, this.CbColumn.Length);

            return clone;
        }
    }
}