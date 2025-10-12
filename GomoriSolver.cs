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
        private SimplexSolver simplexSolver;

        public GomoriSolver(LinearProgrammingModel model)
        {
            originalModel = model.Clone();
            Iterations = new List<SimplexTable>();
            simplexSolver = new SimplexSolver(originalModel);
        }

        public List<SimplexTable> Solve()
        {
            var currentTable = simplexSolver.Solve();
            Iterations.AddRange(simplexSolver.Iterations);

            int gomoriIteration = 0;
            while (true)
            {
                if (IsSolutionInteger(currentTable))
                {
                    currentTable.Description = "Optimal Integer Solution Found";
                    currentTable.IsOptimal = true;
                    if(Iterations.Last() != currentTable) Iterations.Add(currentTable.Clone());
                    return Iterations;
                }

                int pivotRow = SelectPivotRowForCut(currentTable);
                if (pivotRow == -1)
                {
                    currentTable.Description = "Could not find a valid row for a Gomori cut.";
                    if(Iterations.Last() != currentTable) Iterations.Add(currentTable.Clone());
                    break;
                }

                gomoriIteration++;
                currentTable.Description = $"Gomori Iteration {gomoriIteration}: Add Cut";

                var cutConstraint = GenerateGomoriCut(currentTable, pivotRow);
                currentTable.AddConstraintRow(cutConstraint, $"s{originalModel.ConstraintTypes.Length + gomoriIteration}");

                Iterations.Add(currentTable.Clone());

                simplexSolver.currentTable = currentTable;
                simplexSolver.SolveDualSimplex();
                currentTable = simplexSolver.currentTable;

                if (!currentTable.IsOptimal)
                {
                    currentTable.Description = "Problem became infeasible after adding cut.";
                    if(Iterations.Last() != currentTable) Iterations.Add(currentTable.Clone());
                    break;
                }
            }

            return Iterations;
        }

        private bool IsSolutionInteger(SimplexTable table)
        {
            for (int i = 0; i < table.Table.GetLength(0) - 1; i++)
            {
                if (table.BasisVariables[i].StartsWith("x"))
                {
                    int varIndex = int.Parse(table.BasisVariables[i].Substring(1)) - 1;
                    if (varIndex < originalModel.IsInteger.Length && originalModel.IsInteger[varIndex])
                    {
                        double value = table.Table[i, 0];
                        if (Math.Abs(value - Math.Round(value)) > Epsilon)
                        {
                            return false;
                        }
                    }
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
                 if (table.BasisVariables[i].StartsWith("x"))
                {
                    int varIndex = int.Parse(table.BasisVariables[i].Substring(1)) - 1;
                    if (varIndex < originalModel.IsInteger.Length && originalModel.IsInteger[varIndex])
                    {
                        double value = table.Table[i, 0];
                        double fractionalPart = value - Math.Floor(value);
                        if (fractionalPart > Epsilon && fractionalPart > maxFractionalPart)
                        {
                            maxFractionalPart = fractionalPart;
                            pivotRow = i;
                        }
                    }
                }
            }
            return pivotRow;
        }

        private double[] GenerateGomoriCut(SimplexTable table, int pivotRow)
        {
            int cols = table.Table.GetLength(1);
            var cut = new double[cols];

            double f0 = table.Table[pivotRow, 0] - Math.Floor(table.Table[pivotRow, 0]);
            cut[0] = -f0;

            for (int j = 1; j < cols; j++)
            {
                double val = table.Table[pivotRow, j];
                double fj = val - Math.Floor(val);
                cut[j] = -fj;
            }

            return cut;
        }
    }
}