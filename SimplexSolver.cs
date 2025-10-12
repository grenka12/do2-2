using System;
using System.Collections.Generic;
using System.Linq;

namespace SimplexMethodSolver
{
    public class SimplexSolver
    {
        private LinearProgrammingModel originalModel;
        private List<SimplexTable> iterations;
        private SimplexTable currentTable;

        public SimplexSolver(LinearProgrammingModel model)
        {
            originalModel = model.Clone();
            iterations = new List<SimplexTable>();
        }

        public List<SimplexTable> Solve()
        {
            // Solve primal problem first, then convert to dual representation
            SolvePrimalProblem();
            return iterations;
        }

        private void SolvePrimalProblem()
        {
            CreateInitialPrimalTable();
            SolvePrimalSimplex();
            ConvertToDualSolution();
        }

        private void CreateInitialPrimalTable()
        {
            // Add slack variables to convert ≤ constraints to equations
            int originalVars = originalModel.VariablesCount; // 3
            int constraintsCount = originalModel.RightHandSide.Length; // 3
            int totalVars = originalVars + constraintsCount; // 6 total variables

            currentTable = new SimplexTable(constraintsCount + 1, totalVars + 1); // +1 for RHS
            currentTable.IterationNumber = 0;
            currentTable.Description = "Початкова симплекс-таблиця";

            // Create headers - fix to show correct format
            currentTable.Headers = new string[totalVars + 3]; // yb, cb, P0, x1, x2, x3, s1, s2, s3
            currentTable.Headers[0] = "xb";
            currentTable.Headers[1] = "cb";
            currentTable.Headers[2] = "P0";
            currentTable.Headers[3] = "x1";
            currentTable.Headers[4] = "x2";
            currentTable.Headers[5] = "x3";
            currentTable.Headers[6] = "s1";
            currentTable.Headers[7] = "s2";
            currentTable.Headers[8] = "s3";

            // Fill constraint matrix with slack variables
            for (int i = 0; i < constraintsCount; i++)
            {
                // RHS
                currentTable.Table[i, 0] = originalModel.RightHandSide[i];

                // Original variables
                for (int j = 0; j < originalVars; j++)
                {
                    currentTable.Table[i, j + 1] = originalModel.ConstraintMatrix[i, j];
                }

                // Slack variables (identity matrix)
                for (int j = 0; j < constraintsCount; j++)
                {
                    currentTable.Table[i, originalVars + j + 1] = (i == j) ? 1 : 0;
                }
            }

            // Objective row
            int objRow = constraintsCount;
            currentTable.Table[objRow, 0] = 0; // Initial objective value

            // Original variables (negative for maximization problem)
            for (int j = 0; j < originalVars; j++)
            {
                currentTable.Table[objRow, j + 1] = -originalModel.ObjectiveCoefficients[j];
            }

            // Slack variables have 0 coefficient in objective
            for (int j = 0; j < constraintsCount; j++)
            {
                currentTable.Table[objRow, originalVars + j + 1] = 0;
            }

            // Set initial basis (slack variables)
            for (int i = 0; i < constraintsCount; i++)
            {
                currentTable.BasisVariables[i] = $"s{i + 1}";
                currentTable.CbColumn[i] = 0; // Slack variables have 0 coefficient
            }
            currentTable.BasisVariables[constraintsCount] = "F";
            currentTable.CbColumn[constraintsCount] = 0;

            iterations.Add(currentTable.Clone());
        }

        private void SolvePrimalSimplex()
        {
            int maxIterations = 10;
            int iteration = 1;

            while (iteration <= maxIterations)
            {
                if (IsOptimal())
                {
                    currentTable.IsOptimal = true;
                    currentTable.ObjectiveValue = currentTable.Table[currentTable.Table.GetLength(0) - 1, 0];
                    break;
                }

                // Find entering variable (most negative in objective row)
                int pivotCol = FindEnteringVariable();
                if (pivotCol == -1)
                {
                    break;
                }

                // Find leaving variable (minimum ratio test)
                int pivotRow = FindLeavingVariable(pivotCol);
                if (pivotRow == -1)
                {
                    currentTable.IsUnbounded = true;
                    break;
                }

                // Perform pivot operation
                PerformPivotOperation(pivotRow, pivotCol);

                currentTable.IterationNumber = iteration;
                currentTable.Description = $"Ітерація {iteration}";
                currentTable.PivotRow = pivotRow;
                currentTable.PivotColumn = pivotCol - 1;

                iterations.Add(currentTable.Clone());
                iteration++;
            }
        }

        public List<SimplexTable> SolveGomori()
        {
            SolvePrimalProblem();

            int gomoriIteration = 0;
            while (gomoriIteration < 20) // Safety break
            {
                if (IsSolutionInteger())
                {
                    currentTable.Description = "Optimal Integer Solution Found";
                    currentTable.IsOptimal = true;
                    iterations.Add(currentTable.Clone());
                    return iterations;
                }

                int pivotRow = SelectPivotRowForCut();
                if (pivotRow == -1)
                {
                    currentTable.Description = "Could not find a valid row for a Gomori cut.";
                    iterations.Add(currentTable.Clone());
                    break;
                }

                gomoriIteration++;
                currentTable.Description = $"Gomori Iteration {gomoriIteration}: Add Cut";

                var cutConstraint = GenerateGomoriCut(pivotRow);
                currentTable.AddConstraintRow(cutConstraint, $"s{originalModel.ConstraintTypes.Length + gomoriIteration}");

                iterations.Add(currentTable.Clone());

                SolveDualSimplex();

                if (!currentTable.IsOptimal)
                {
                    currentTable.Description = "Problem became infeasible after adding cut.";
                    iterations.Add(currentTable.Clone());
                    break;
                }
            }

            return iterations;
        }

        private bool IsSolutionInteger()
        {
            for (int i = 0; i < currentTable.Table.GetLength(0) - 1; i++)
            {
                if (currentTable.BasisVariables[i] != null && currentTable.BasisVariables[i].StartsWith("x"))
                {
                    int varIndex = int.Parse(currentTable.BasisVariables[i].Substring(1)) - 1;
                    if (varIndex < originalModel.IsInteger.Length && originalModel.IsInteger[varIndex])
                    {
                        double value = currentTable.Table[i, 0];
                        if (Math.Abs(value - Math.Round(value)) > 1e-9)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        private int SelectPivotRowForCut()
        {
            int pivotRow = -1;
            double maxFractionalPart = 0;
            for (int i = 0; i < currentTable.Table.GetLength(0) - 1; i++)
            {
                if (currentTable.BasisVariables[i] != null && currentTable.BasisVariables[i].StartsWith("x"))
                {
                    int varIndex = int.Parse(currentTable.BasisVariables[i].Substring(1)) - 1;
                    if (varIndex < originalModel.IsInteger.Length && originalModel.IsInteger[varIndex])
                    {
                        double value = currentTable.Table[i, 0];
                        double fractionalPart = value - Math.Floor(value);
                        if (fractionalPart > 1e-9 && fractionalPart > maxFractionalPart)
                        {
                            maxFractionalPart = fractionalPart;
                            pivotRow = i;
                        }
                    }
                }
            }
            return pivotRow;
        }

        private double[] GenerateGomoriCut(int pivotRow)
        {
            int cols = currentTable.Table.GetLength(1);
            var cut = new double[cols];

            double f0 = currentTable.Table[pivotRow, 0] - Math.Floor(currentTable.Table[pivotRow, 0]);
            cut[0] = -f0;

            for (int j = 1; j < cols; j++)
            {
                double val = currentTable.Table[pivotRow, j];
                double fj = val - Math.Floor(val);
                cut[j] = -fj;
            }

            return cut;
        }

        private void SolveDualSimplex()
        {
            int maxIterations = 20;
            int iteration = 1;

            while (iteration <= maxIterations)
            {
                int pivotRow = FindDualLeavingVariable();
                if (pivotRow == -1)
                {
                    currentTable.IsOptimal = true;
                    currentTable.ObjectiveValue = currentTable.Table[currentTable.Table.GetLength(0) - 1, 0];
                    return;
                }

                int pivotCol = FindDualEnteringVariable(pivotRow);
                if (pivotCol == -1)
                {
                    currentTable.IsOptimal = false;
                    currentTable.IsUnbounded = true; // Primal Infeasible
                    currentTable.Description = "Dual Unbounded (Primal Infeasible)";
                    iterations.Add(currentTable.Clone());
                    return;
                }

                PerformPivotOperation(pivotRow, pivotCol);
                currentTable.Description = $"Iteration {iterations.Count} (Dual Simplex)";
                iteration++;
            }
        }

        private int FindDualLeavingVariable()
        {
            int leavingRow = -1;
            double mostNegative = -1e-9;
            for (int i = 0; i < currentTable.Table.GetLength(0) - 1; i++)
            {
                if (currentTable.Table[i, 0] < mostNegative)
                {
                    mostNegative = currentTable.Table[i, 0];
                    leavingRow = i;
                }
            }
            return leavingRow;
        }

        private int FindDualEnteringVariable(int pivotRow)
        {
            int objRow = currentTable.Table.GetLength(0) - 1;
            int enteringCol = -1;
            double minRatio = double.MaxValue;

            for (int j = 1; j < currentTable.Table.GetLength(1); j++)
            {
                if (currentTable.Table[pivotRow, j] < -1e-9)
                {
                    double ratio = Math.Abs(currentTable.Table[objRow, j] / currentTable.Table[pivotRow, j]);
                    if (ratio < minRatio)
                    {
                        minRatio = ratio;
                        enteringCol = j;
                    }
                }
            }
            return enteringCol;
        }

        private bool IsOptimal()
        {
            int objRow = currentTable.Table.GetLength(0) - 1;

            // Check if all coefficients in objective row are non-negative
            for (int j = 1; j < currentTable.Table.GetLength(1); j++)
            {
                if (currentTable.Table[objRow, j] < -1e-10)
                {
                    return false;
                }
            }
            return true;
        }

        private int FindEnteringVariable()
        {
            int objRow = currentTable.Table.GetLength(0) - 1;
            int enteringCol = -1;
            double mostNegative = 0;

            // Find most negative coefficient in objective row
            for (int j = 1; j < currentTable.Table.GetLength(1); j++)
            {
                if (currentTable.Table[objRow, j] < mostNegative)
                {
                    mostNegative = currentTable.Table[objRow, j];
                    enteringCol = j;
                }
            }

            return enteringCol;
        }

        private int FindLeavingVariable(int enteringCol)
        {
            int constraintsCount = currentTable.Table.GetLength(0) - 1;
            int leavingRow = -1;
            double minRatio = double.MaxValue;

            // Minimum ratio test
            for (int i = 0; i < constraintsCount; i++)
            {
                if (currentTable.Table[i, enteringCol] > 1e-10)
                {
                    double ratio = currentTable.Table[i, 0] / currentTable.Table[i, enteringCol];
                    if (ratio >= 0 && ratio < minRatio)
                    {
                        minRatio = ratio;
                        leavingRow = i;
                    }
                }
            }

            return leavingRow;
        }

        private void PerformPivotOperation(int pivotRow, int pivotCol)
        {
            double pivotElement = currentTable.Table[pivotRow, pivotCol];

            // Update basis variable
            if (pivotCol <= originalModel.VariablesCount)
            {
                currentTable.BasisVariables[pivotRow] = $"x{pivotCol}";
                currentTable.CbColumn[pivotRow] = originalModel.ObjectiveCoefficients[pivotCol - 1];
            }
            else
            {
                int slackIndex = pivotCol - originalModel.VariablesCount;
                currentTable.BasisVariables[pivotRow] = $"s{slackIndex}";
                currentTable.CbColumn[pivotRow] = 0;
            }

            // Create new table
            var newTable = currentTable.Clone();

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

            currentTable = newTable;
        }
    }
}