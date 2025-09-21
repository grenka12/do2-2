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