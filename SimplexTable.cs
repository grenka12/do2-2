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

        public void AddConstraintRow(double[] constraint, string basisVariable)
        {
            int oldRows = Table.GetLength(0);
            int oldCols = Table.GetLength(1);
            int newRows = oldRows + 1;
            int newCols = oldCols + 1;

            var newTableData = new double[newRows, newCols];
            var newBasisVariables = new string[newRows];
            var newCbColumn = new double[newRows];

            // Update headers
            var newHeaders = new List<string>(Headers);
            newHeaders.Add(basisVariable);
            Headers = newHeaders.ToArray();

            // Copy constraint rows, leaving a gap for the new one
            for (int i = 0; i < oldRows - 1; i++)
            {
                for (int j = 0; j < oldCols; j++)
                {
                    newTableData[i, j] = Table[i, j];
                }
                newBasisVariables[i] = BasisVariables[i];
                newCbColumn[i] = CbColumn[i];
            }

            // Add the new constraint row data
            int newRowIndex = oldRows - 1;
            for (int j = 0; j < constraint.Length; j++)
            {
                newTableData[newRowIndex, j] = constraint[j];
            }
            newTableData[newRowIndex, newCols - 1] = 1; // New slack variable
            newBasisVariables[newRowIndex] = basisVariable;
            newCbColumn[newRowIndex] = 0;

            // Copy objective row to the new last row
            for (int j = 0; j < oldCols; j++)
            {
                newTableData[newRows - 1, j] = Table[oldRows - 1, j];
            }
            newTableData[newRows - 1, 0] = Table[oldRows - 1, 0]; // Objective value
            newBasisVariables[newRows - 1] = BasisVariables[oldRows - 1];
            newCbColumn[newRows - 1] = CbColumn[oldRows - 1];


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