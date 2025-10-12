using System;
using System.Collections.Generic;
using System.Linq;

namespace SimplexMethodSolver
{
    public class GomoriSolver
    {
        private LinearProgrammingModel originalModel;
        public List<SimplexTable> Iterations { get; private set; }
        private const double Epsilon = 1e-9;

        public GomoriSolver(LinearProgrammingModel model)
        {
            originalModel = model.Clone();
            Iterations = new List<SimplexTable>();
        }

        public List<SimplexTable> Solve()
        {
            var simplexSolver = new SimplexSolver(originalModel);
            var currentTable = simplexSolver.Solve();
            Iterations.AddRange(simplexSolver.Iterations);

            int gomoriIteration = 0;
            while (gomoriIteration < 10) // Safety break
            {
                currentTable.Description = $"Gomori Iteration {gomoriIteration + 1}";

                if (IsSolutionInteger(currentTable))
                {
                    currentTable.Description += " - Optimal Integer Solution Found";
                    currentTable.IsOptimal = true;
                    Iterations.Add(currentTable.Clone());
                    return Iterations;
                }

                int pivotRow = SelectPivotRowForCut(currentTable);
                if (pivotRow == -1)
                {
                    // Should not happen if solution is not integer
                    break;
                }

                var cutConstraint = GenerateGomoriCut(currentTable, pivotRow);

                currentTable.AddConstraintRow(cutConstraint, $"g{gomoriIteration + 1}");
                currentTable.Description += " - Gomori Cut Added";
                Iterations.Add(currentTable.Clone());

                // Re-solve using Dual Simplex
                var dualSolver = new SimplexSolver(originalModel)
                {
                    CurrentTable = currentTable, // Start with the modified table
                    Iterations = this.Iterations // Continue the iteration log
                };
                dualSolver.SolveDualSimplex();
                currentTable = dualSolver.CurrentTable;

                gomoriIteration++;
            }

            return Iterations;
        }

        private bool IsSolutionInteger(SimplexTable table)
        {
            for (int i = 0; i < table.Table.GetLength(0) - 1; i++)
            {
                double value = table.Table[i, 0];
                if (Math.Abs(value - Math.Round(value)) > Epsilon)
                {
                    return false;
                }
            }
            return true;
        }

        private int SelectPivotRowForCut(SimplexTable table)
        {
            int pivotRow = -1;
            double maxFractionalPart = 0;
            for (int i = 0; i < table.Table.GetLength(0) - 1; i++)
            {
                double value = table.Table[i, 0];
                double fractionalPart = value - Math.Floor(value);
                if (fractionalPart > Epsilon && fractionalPart > maxFractionalPart)
                {
                    maxFractionalPart = fractionalPart;
                    pivotRow = i;
                }
            }
            return pivotRow;
        }

        private double[] GenerateGomoriCut(SimplexTable table, int pivotRow)
        {
            int cols = table.Table.GetLength(1);
            var cut = new double[cols];

            // The cut is of the form: Σ(f_ij * x_j) >= f_i0
            // Or in canonical form for adding to the tableau: -Σ(f_ij * x_j) <= -f_i0

            // RHS of the cut constraint
            cut[0] = -(table.Table[pivotRow, 0] - Math.Floor(table.Table[pivotRow, 0]));

            // Coefficients of the cut constraint
            for (int j = 1; j < cols; j++)
            {
                cut[j] = -(table.Table[pivotRow, j] - Math.Floor(table.Table[pivotRow, j]));
            }

            return cut;
        }
    }
}