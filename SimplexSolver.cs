using System;
using System.Collections.Generic;
using System.Linq;

namespace SimplexMethodSolver
{
    public class SimplexSolver
    {
        private LinearProgrammingModel originalModel;
        public List<SimplexTable> Iterations { get; private set; }
        public SimplexTable CurrentTable { get; private set; }

        public SimplexSolver(LinearProgrammingModel model)
        {
            originalModel = model.Clone();
            Iterations = new List<SimplexTable>();
        }

        public SimplexTable Solve()
        {
            CreateInitialPrimalTable();
            SolvePrimalSimplex();
            return CurrentTable;
        }

        private void CreateInitialPrimalTable()
        {
            int originalVars = originalModel.VariablesCount;
            int constraintsCount = originalModel.RightHandSide.Length;
            int totalVars = originalVars + constraintsCount;

            CurrentTable = new SimplexTable(constraintsCount + 1, totalVars + 1);
            CurrentTable.IterationNumber = 0;
            CurrentTable.Description = "Initial Simplex Table";

            // Create headers
            var headers = new List<string> { "xb", "cb", "P0" };
            for (int i = 1; i <= originalVars; i++) headers.Add($"x{i}");
            for (int i = 1; i <= constraintsCount; i++) headers.Add($"s{i}");
            CurrentTable.Headers = headers.ToArray();

            // Fill constraint matrix with slack variables
            for (int i = 0; i < constraintsCount; i++)
            {
                CurrentTable.Table[i, 0] = originalModel.RightHandSide[i];
                for (int j = 0; j < originalVars; j++)
                {
                    CurrentTable.Table[i, j + 1] = originalModel.ConstraintMatrix[i, j];
                }
                for (int j = 0; j < constraintsCount; j++)
                {
                    CurrentTable.Table[i, originalVars + j + 1] = (i == j) ? 1 : 0;
                }
            }

            // Objective row
            int objRow = constraintsCount;
            CurrentTable.Table[objRow, 0] = 0; // Initial objective value
            for (int j = 0; j < originalVars; j++)
            {
                CurrentTable.Table[objRow, j + 1] = -originalModel.ObjectiveCoefficients[j];
            }

            // Set initial basis
            for (int i = 0; i < constraintsCount; i++)
            {
                CurrentTable.BasisVariables[i] = $"s{i + 1}";
                CurrentTable.CbColumn[i] = 0;
            }
            CurrentTable.BasisVariables[constraintsCount] = "F";
            CurrentTable.CbColumn[constraintsCount] = 0;

            Iterations.Add(CurrentTable.Clone());
        }

        private void SolvePrimalSimplex()
        {
            int maxIterations = 20;
            int iteration = 1;

            while (iteration <= maxIterations)
            {
                if (IsOptimal())
                {
                    CurrentTable.IsOptimal = true;
                    CurrentTable.ObjectiveValue = CurrentTable.Table[CurrentTable.Table.GetLength(0) - 1, 0];
                    break;
                }

                int pivotCol = FindEnteringVariable();
                if (pivotCol == -1) break;

                int pivotRow = FindLeavingVariable(pivotCol);
                if (pivotRow == -1)
                {
                    CurrentTable.IsUnbounded = true;
                    break;
                }

                PerformPivotOperation(pivotRow, pivotCol, $"Iteration {iteration} (Primal)");
                iteration++;
            }
        }

        public void SolveDualSimplex()
        {
            int maxIterations = 20;
            int iteration = 1;

            while (iteration <= maxIterations)
            {
                if (IsDualFeasible())
                {
                    CurrentTable.IsOptimal = true;
                    CurrentTable.ObjectiveValue = CurrentTable.Table[CurrentTable.Table.GetLength(0) - 1, 0];
                    break;
                }

                int pivotRow = FindDualLeavingVariable();
                if (pivotRow == -1)
                {
                    // This indicates dual unboundedness, meaning primal infeasibility
                    CurrentTable.IsUnbounded = true;
                    break;
                }

                int pivotCol = FindDualEnteringVariable(pivotRow);
                if (pivotCol == -1)
                {
                    // Should not happen if a valid pivot row was found
                    break;
                }

                PerformPivotOperation(pivotRow, pivotCol, $"Iteration {iteration} (Dual)");
                iteration++;
            }
        }

        private bool IsOptimal()
        {
            int objRow = CurrentTable.Table.GetLength(0) - 1;
            for (int j = 1; j < CurrentTable.Table.GetLength(1); j++)
            {
                if (CurrentTable.Table[objRow, j] < -1e-9) return false;
            }
            return true;
        }

        private bool IsDualFeasible()
        {
            // A dual feasible solution requires all RHS values (P0 column) to be non-negative.
            for (int i = 0; i < CurrentTable.Table.GetLength(0) - 1; i++)
            {
                if (CurrentTable.Table[i, 0] < -1e-9) return false;
            }
            return true;
        }

        private int FindEnteringVariable()
        {
            int objRow = CurrentTable.Table.GetLength(0) - 1;
            int enteringCol = -1;
            double mostNegative = 0;
            for (int j = 1; j < CurrentTable.Table.GetLength(1); j++)
            {
                if (CurrentTable.Table[objRow, j] < mostNegative)
                {
                    mostNegative = CurrentTable.Table[objRow, j];
                    enteringCol = j;
                }
            }
            return enteringCol;
        }

        private int FindLeavingVariable(int enteringCol)
        {
            int constraintsCount = CurrentTable.Table.GetLength(0) - 1;
            int leavingRow = -1;
            double minRatio = double.MaxValue;
            for (int i = 0; i < constraintsCount; i++)
            {
                if (CurrentTable.Table[i, enteringCol] > 1e-9)
                {
                    double ratio = CurrentTable.Table[i, 0] / CurrentTable.Table[i, enteringCol];
                    if (ratio >= 0 && ratio < minRatio)
                    {
                        minRatio = ratio;
                        leavingRow = i;
                    }
                }
            }
            return leavingRow;
        }

        private int FindDualLeavingVariable()
        {
            // In the dual simplex, the leaving variable is in the row with the most negative value in the P0 column.
            int leavingRow = -1;
            double mostNegative = 0;
            for (int i = 0; i < CurrentTable.Table.GetLength(0) - 1; i++)
            {
                if (CurrentTable.Table[i, 0] < mostNegative)
                {
                    mostNegative = CurrentTable.Table[i, 0];
                    leavingRow = i;
                }
            }
            return leavingRow;
        }

        private int FindDualEnteringVariable(int pivotRow)
        {
            // The entering variable is chosen by the minimum ratio test on the objective row.
            int objRow = CurrentTable.Table.GetLength(0) - 1;
            int enteringCol = -1;
            double minRatio = double.MaxValue;

            for (int j = 1; j < CurrentTable.Table.GetLength(1); j++)
            {
                // Denominator must be negative for the dual simplex ratio test.
                if (CurrentTable.Table[pivotRow, j] < -1e-9)
                {
                    double ratio = Math.Abs(CurrentTable.Table[objRow, j] / CurrentTable.Table[pivotRow, j]);
                    if (ratio < minRatio)
                    {
                        minRatio = ratio;
                        enteringCol = j;
                    }
                }
            }
            return enteringCol;
        }

        private void PerformPivotOperation(int pivotRow, int pivotCol, string description)
        {
            var newTable = CurrentTable.Clone();
            newTable.Description = description;
            newTable.PivotRow = pivotRow;
            newTable.PivotColumn = pivotCol -1; // Adjust for display

            double pivotElement = newTable.Table[pivotRow, pivotCol];

            // Update basis variable
            newTable.BasisVariables[pivotRow] = newTable.Headers[pivotCol + 2]; // +2 to align with table columns

            // Find the new Cb value from the original model's objective function
            string newBasisVar = newTable.BasisVariables[pivotRow];
            if (newBasisVar.StartsWith("x"))
            {
                int varIndex = int.Parse(newBasisVar.Substring(1)) - 1;
                if(varIndex < originalModel.ObjectiveCoefficients.Length)
                    newTable.CbColumn[pivotRow] = originalModel.ObjectiveCoefficients[varIndex];
                else
                    newTable.CbColumn[pivotRow] = 0;
            }
            else // It's a slack variable
            {
                newTable.CbColumn[pivotRow] = 0;
            }

            // Normalize pivot row
            for (int j = 0; j < newTable.Table.GetLength(1); j++)
            {
                newTable.Table[pivotRow, j] /= pivotElement;
            }

            // Eliminate other elements in pivot column
            for (int i = 0; i < newTable.Table.GetLength(0); i++)
            {
                if (i != pivotRow)
                {
                    double multiplier = newTable.Table[i, pivotCol];
                    for (int j = 0; j < newTable.Table.GetLength(1); j++)
                    {
                        newTable.Table[i, j] -= multiplier * newTable.Table[pivotRow, j];
                    }
                }
            }

            CurrentTable = newTable;
            CurrentTable.IterationNumber = Iterations.Count;
            Iterations.Add(CurrentTable.Clone());
        }
    }
}