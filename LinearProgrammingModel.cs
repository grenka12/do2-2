using System;

namespace SimplexMethodSolver
{
    public enum ConstraintType
    {
        LessOrEqual,
        GreaterOrEqual,
        Equal
    }

    public class LinearProgrammingModel
    {
        public int VariablesCount { get; set; }
        public bool IsMaximization { get; set; }
        public double[] ObjectiveCoefficients { get; set; }
        public double[,] ConstraintMatrix { get; set; }
        public double[] RightHandSide { get; set; }
        public ConstraintType[] ConstraintTypes { get; set; }
        public bool[] IsInteger { get; set; }

        public LinearProgrammingModel()
        {
        }

        public LinearProgrammingModel Clone()
        {
            var clone = new LinearProgrammingModel
            {
                VariablesCount = this.VariablesCount,
                IsMaximization = this.IsMaximization,
                ObjectiveCoefficients = new double[this.ObjectiveCoefficients.Length],
                ConstraintMatrix = new double[this.ConstraintMatrix.GetLength(0), this.ConstraintMatrix.GetLength(1)],
                RightHandSide = new double[this.RightHandSide.Length],
                ConstraintTypes = new ConstraintType[this.ConstraintTypes.Length],
                IsInteger = new bool[this.VariablesCount]
            };

            Array.Copy(this.ObjectiveCoefficients, clone.ObjectiveCoefficients, this.ObjectiveCoefficients.Length);
            Array.Copy(this.ConstraintMatrix, clone.ConstraintMatrix, this.ConstraintMatrix.Length);
            Array.Copy(this.RightHandSide, clone.RightHandSide, this.RightHandSide.Length);
            Array.Copy(this.ConstraintTypes, clone.ConstraintTypes, this.ConstraintTypes.Length);
            if (this.IsInteger != null)
            {
                clone.IsInteger = new bool[this.IsInteger.Length];
                Array.Copy(this.IsInteger, clone.IsInteger, this.IsInteger.Length);
            }

            return clone;
        }
    }
}