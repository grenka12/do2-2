using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SimplexMethodSolver
{
    public partial class MainWindow : Window
    {
        private SimplexSolver solver;
        private LinearProgrammingModel model;
        private List<SimplexTable> solutionSteps;
        private int currentStepIndex = 0;

        public MainWindow()
        {
            InitializeComponent();
            GenerateInputFields();
        }

        private void LoadExample_Click(object sender, RoutedEventArgs e)
        {
            // Load the example from methodology
            txtVariablesCount.Text = "3";
            txtConstraintsCount.Text = "3";
            GenerateInputFields();

            // Set objective function: F = 10x₁ + 14x₂ + 12x₃ → max
            rbMaximize.IsChecked = true;
            var objCoeffs = new double[] { 10, 14, 12 };
            for (int i = 0; i < 3; i++)
            {
                var txtBox = (TextBox)pnlObjectiveCoeffs.Children
                    .OfType<TextBox>()
                    .FirstOrDefault(tb => tb.Name == $"txtObjCoeff{i}");
                txtBox.Text = objCoeffs[i].ToString();
            }

            // Set constraints
            var constraints = new double[,] { {4, 2, 1}, {3, 1, 3}, {1, 2, 5} };
            var rhs = new double[] { 180, 210, 244 };

            for (int i = 0; i < 3; i++)
            {
                var constraintPanel = (StackPanel)pnlConstraints.Children[i];

                for (int j = 0; j < 3; j++)
                {
                    var txtBox = (TextBox)constraintPanel.Children
                        .OfType<TextBox>()
                        .FirstOrDefault(tb => tb.Name == $"txtConstrCoeff{i}_{j}");
                    txtBox.Text = constraints[i, j].ToString();
                }

                var txtRHS = (TextBox)constraintPanel.Children
                    .OfType<TextBox>()
                    .FirstOrDefault(tb => tb.Name == $"txtConstrRHS{i}");
                txtRHS.Text = rhs[i].ToString();

                var cmbType = (ComboBox)constraintPanel.Children
                    .OfType<ComboBox>()
                    .FirstOrDefault(cb => cb.Name == $"cmbConstrType{i}");
                cmbType.SelectedIndex = 0; // ≤
            }

            btnSolve.IsEnabled = true;
        }

        private void GenerateInputs_Click(object sender, RoutedEventArgs e)
        {
            GenerateInputFields();
        }

        private void GenerateInputFields()
        {
            try
            {
                int variablesCount = int.Parse(txtVariablesCount.Text);
                int constraintsCount = int.Parse(txtConstraintsCount.Text);

                if (variablesCount < 1 || variablesCount > 10 || constraintsCount < 1 || constraintsCount > 10)
                {
                    MessageBox.Show("Кількість змінних та обмежень має бути від 1 до 10", "Помилка", 
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                GenerateObjectiveFunction(variablesCount);
                GenerateConstraints(variablesCount, constraintsCount);
                btnSolve.IsEnabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка при генерації полів: " + ex.Message, "Помилка", 
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateObjectiveFunction(int variablesCount)
        {
            pnlObjectiveCoeffs.Children.Clear();
            if(pnlIntegerVars != null) pnlIntegerVars.Children.Clear();

            Label lblF = new Label { Content = "F = " };
            pnlObjectiveCoeffs.Children.Add(lblF);

            for (int i = 0; i < variablesCount; i++)
            {
                if (i > 0)
                {
                    Label lblPlus = new Label { Content = " + " };
                    pnlObjectiveCoeffs.Children.Add(lblPlus);
                }

                TextBox txtCoeff = new TextBox 
                { 
                    Name = $"txtObjCoeff{i}", 
                    Width = 50, 
                    Margin = new Thickness(2),
                    Text = "1"
                };
                pnlObjectiveCoeffs.Children.Add(txtCoeff);

                Label lblVar = new Label { Content = $"x{i + 1}" };
                pnlObjectiveCoeffs.Children.Add(lblVar);
            }

            Label lblTarget = new Label { Content = " → max" };
            pnlObjectiveCoeffs.Children.Add(lblTarget);

            if (pnlIntegerVars != null)
            {
                Label lblInteger = new Label { Content = "Integer Variables:" };
                pnlIntegerVars.Children.Add(lblInteger);
                for (int i = 0; i < variablesCount; i++)
                {
                    CheckBox chkInteger = new CheckBox
                    {
                        Name = $"chkInteger{i}",
                        Content = $"x{i + 1}",
                        IsChecked = true,
                        Margin = new Thickness(5)
                    };
                    pnlIntegerVars.Children.Add(chkInteger);
                }
            }
        }

        private void GenerateConstraints(int variablesCount, int constraintsCount)
        {
            pnlConstraints.Children.Clear();

            for (int i = 0; i < constraintsCount; i++)
            {
                StackPanel constraint = new StackPanel 
                { 
                    Orientation = Orientation.Horizontal, 
                    Margin = new Thickness(5) 
                };

                // Coefficients
                for (int j = 0; j < variablesCount; j++)
                {
                    if (j > 0)
                    {
                        Label lblPlus = new Label { Content = " + " };
                        constraint.Children.Add(lblPlus);
                    }

                    TextBox txtCoeff = new TextBox 
                    { 
                        Name = $"txtConstrCoeff{i}_{j}", 
                        Width = 50, 
                        Margin = new Thickness(2),
                        Text = "1"
                    };
                    constraint.Children.Add(txtCoeff);

                    Label lblVar = new Label { Content = $"x{j + 1}" };
                    constraint.Children.Add(lblVar);
                }

                // Constraint type
                ComboBox cmbType = new ComboBox 
                { 
                    Name = $"cmbConstrType{i}", 
                    Width = 60, 
                    Margin = new Thickness(10, 2, 10, 2) 
                };
                cmbType.Items.Add("≤");
                cmbType.Items.Add("≥");
                cmbType.Items.Add("=");
                cmbType.SelectedIndex = 0;
                constraint.Children.Add(cmbType);

                // Right-hand side
                TextBox txtRHS = new TextBox 
                { 
                    Name = $"txtConstrRHS{i}", 
                    Width = 60, 
                    Margin = new Thickness(2),
                    Text = "100"
                };
                constraint.Children.Add(txtRHS);

                pnlConstraints.Children.Add(constraint);
            }
        }

        private void Solve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                model = CreateModelFromInput();

                if (!ValidateInput(model))
                    return;

                if (rbGomori.IsChecked == true)
                {
                    var solver = new SimplexSolver(model);
                    solutionSteps = solver.SolveGomori();
                }
                else
                {
                    var solver = new SimplexSolver(model);
                    solutionSteps = solver.Solve();
                }

                currentStepIndex = 0;
                btnShowStep.IsEnabled = true;
                btnShowAll.IsEnabled = true;

                // Switch to solution tab
                var tabControl = (TabControl)((Grid)Content).Children[1];
                tabControl.SelectedIndex = 1;

                DisplayInitialProblem();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error during solution: " + ex.Message, "Error",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private LinearProgrammingModel CreateModelFromInput()
        {
            int variablesCount = int.Parse(txtVariablesCount.Text);
            int constraintsCount = int.Parse(txtConstraintsCount.Text);

            var model = new LinearProgrammingModel
            {
                VariablesCount = variablesCount,
                IsMaximization = rbMaximize.IsChecked == true,
                ObjectiveCoefficients = new double[variablesCount],
                ConstraintMatrix = new double[constraintsCount, variablesCount],
                RightHandSide = new double[constraintsCount],
                ConstraintTypes = new ConstraintType[constraintsCount],
                IsInteger = new bool[variablesCount]
            };

            // Objective coefficients and integer flags
            for (int i = 0; i < variablesCount; i++)
            {
                var txtBox = (TextBox)pnlObjectiveCoeffs.Children
                    .OfType<TextBox>()
                    .FirstOrDefault(tb => tb.Name == $"txtObjCoeff{i}");
                model.ObjectiveCoefficients[i] = double.Parse(txtBox.Text);

                if (pnlIntegerVars != null)
                {
                    var chkBox = (CheckBox)pnlIntegerVars.Children
                        .OfType<CheckBox>()
                        .FirstOrDefault(cb => cb.Name == $"chkInteger{i}");
                    if (chkBox != null) model.IsInteger[i] = chkBox.IsChecked == true;
                }
            }

            // Constraints
            for (int i = 0; i < constraintsCount; i++)
            {
                var constraintPanel = (StackPanel)pnlConstraints.Children[i];
                
                // Coefficients
                for (int j = 0; j < variablesCount; j++)
                {
                    var txtBox = (TextBox)constraintPanel.Children
                        .OfType<TextBox>()
                        .FirstOrDefault(tb => tb.Name == $"txtConstrCoeff{i}_{j}");
                    model.ConstraintMatrix[i, j] = double.Parse(txtBox.Text);
                }

                // Constraint type
                var cmbType = (ComboBox)constraintPanel.Children
                    .OfType<ComboBox>()
                    .FirstOrDefault(cb => cb.Name == $"cmbConstrType{i}");
                string typeStr = cmbType.SelectedItem.ToString();
                model.ConstraintTypes[i] = typeStr == "≤" ? ConstraintType.LessOrEqual :
                                          typeStr == "≥" ? ConstraintType.GreaterOrEqual :
                                          ConstraintType.Equal;

                // Right-hand side
                var txtRHS = (TextBox)constraintPanel.Children
                    .OfType<TextBox>()
                    .FirstOrDefault(tb => tb.Name == $"txtConstrRHS{i}");
                model.RightHandSide[i] = double.Parse(txtRHS.Text);
            }

            return model;
        }

        private bool ValidateInput(LinearProgrammingModel model)
        {
            // Check for negative RHS values
            for (int i = 0; i < model.RightHandSide.Length; i++)
            {
                if (model.RightHandSide[i] < 0)
                {
                    MessageBox.Show($"Права частина обмеження {i + 1} не може бути від'ємною", 
                                    "Помилка валідації", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            return true;
        }

        private void DisplayInitialProblem()
        {
            pnlSolution.Children.Clear();
            
            TextBlock header = new TextBlock
            {
                Text = "Початкова задача:",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 10)
            };
            pnlSolution.Children.Add(header);

            TextBlock problemText = new TextBlock
            {
                Text = FormatProblemText(model),
                FontFamily = new FontFamily("Consolas"),
                Margin = new Thickness(0, 0, 0, 20)
            };
            pnlSolution.Children.Add(problemText);
        }

        private string FormatProblemText(LinearProgrammingModel model)
        {
            string result = "";
            
            // Objective function
            result += "F = ";
            for (int i = 0; i < model.VariablesCount; i++)
            {
                if (i > 0 && model.ObjectiveCoefficients[i] >= 0)
                    result += " + ";
                else if (model.ObjectiveCoefficients[i] < 0)
                    result += " ";
                
                result += $"{model.ObjectiveCoefficients[i]}x{i + 1}";
            }
            result += $" → {(model.IsMaximization ? "max" : "min")}\n\n";

            // Constraints
            for (int i = 0; i < model.RightHandSide.Length; i++)
            {
                for (int j = 0; j < model.VariablesCount; j++)
                {
                    if (j > 0 && model.ConstraintMatrix[i, j] >= 0)
                        result += " + ";
                    else if (model.ConstraintMatrix[i, j] < 0)
                        result += " ";
                    
                    result += $"{model.ConstraintMatrix[i, j]}x{j + 1}";
                }
                
                string constraintSymbol = model.ConstraintTypes[i] == ConstraintType.LessOrEqual ? "≤" :
                                         model.ConstraintTypes[i] == ConstraintType.GreaterOrEqual ? "≥" : "=";
                result += $" {constraintSymbol} {model.RightHandSide[i]}\n";
            }

            result += "\nxj ≥ 0, j = 1,2,...," + model.VariablesCount;
            
            return result;
        }

        private void ShowNextStep_Click(object sender, RoutedEventArgs e)
        {
            if (currentStepIndex < solutionSteps.Count)
            {
                DisplayStep(solutionSteps[currentStepIndex]);
                currentStepIndex++;
                lblCurrentStep.Content = $"Крок {currentStepIndex} з {solutionSteps.Count}";
                
                if (currentStepIndex >= solutionSteps.Count)
                {
                    btnShowStep.IsEnabled = false;
                    DisplayFinalResult();
                }
            }
        }

        private void ShowAllSteps_Click(object sender, RoutedEventArgs e)
        {
            for (int i = currentStepIndex; i < solutionSteps.Count; i++)
            {
                DisplayStep(solutionSteps[i]);
            }
            currentStepIndex = solutionSteps.Count;
            btnShowStep.IsEnabled = false;
            lblCurrentStep.Content = $"Показано всі {solutionSteps.Count} кроків";
            DisplayFinalResult();
        }

        private void DisplayStep(SimplexTable table)
        {
            GroupBox stepGroup = new GroupBox
            {
                Header = $"Ітерація {table.IterationNumber}: {table.Description}",
                Margin = new Thickness(0, 10, 0, 10)
            };

            Grid tableGrid = CreateTableGrid(table);
            stepGroup.Content = tableGrid;
            pnlSolution.Children.Add(stepGroup);
        }

        private Grid CreateTableGrid(SimplexTable table)
        {
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) }); // Базис
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) }); // Вільний член

            for (int j = 0; j < table.Table.GetLength(1) - 1; j++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            }

            for (int i = 0; i <= table.Table.GetLength(0) + 1; i++) // +1 for multi-row header
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            // Headers
            CreateHeader(grid, 0, 0, "Базис", 2, 2);
            CreateHeader(grid, 0, 2, "Змінні", table.Table.GetLength(1) - 1);
            if (table.Headers != null)
            {
                for (int j = 1; j < table.Table.GetLength(1); j++)
                {
                    if (j + 2 < table.Headers.Length)
                        CreateHeader(grid, 1, j + 1, table.Headers[j + 2]);
                }
            }


            // Data rows
            for (int i = 0; i < table.Table.GetLength(0); i++)
            {
                CreateCell(grid, i + 2, 0, table.BasisVariables[i], true); // Basis
                CreateCell(grid, i + 2, 1, ToFraction(table.Table[i, 0])); // Free term

                for (int j = 1; j < table.Table.GetLength(1); j++)
                {
                    CreateCell(grid, i + 2, j + 1, ToFraction(table.Table[i, j]));
                }
            }

            return grid;
        }

        private void CreateHeader(Grid grid, int row, int col, string text, int colSpan = 1, int rowSpan = 1)
        {
            Border headerBorder = new Border { BorderBrush = Brushes.Black, BorderThickness = new Thickness(1), Background = Brushes.LightGray };
            TextBlock headerText = new TextBlock { Text = text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap };
            headerBorder.Child = headerText;
            Grid.SetRow(headerBorder, row);
            Grid.SetColumn(headerBorder, col);
            if (colSpan > 1) Grid.SetColumnSpan(headerBorder, colSpan);
            if (rowSpan > 1) Grid.SetRowSpan(headerBorder, rowSpan);
            grid.Children.Add(headerBorder);
        }

        private void CreateCell(Grid grid, int row, int col, string text, bool isBold = false)
        {
            Border cellBorder = new Border { BorderBrush = Brushes.Black, BorderThickness = new Thickness(1) };
            TextBlock cellText = new TextBlock { Text = text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            if (isBold) cellText.FontWeight = FontWeights.Bold;
            cellBorder.Child = cellText;
            Grid.SetRow(cellBorder, row);
            Grid.SetColumn(cellBorder, col);
            grid.Children.Add(cellBorder);
        }

        public static string ToFraction(double value, double tolerance = 1e-9)
        {
            if (Math.Abs(value - Math.Round(value)) < tolerance)
                return Math.Round(value).ToString();

            int sign = Math.Sign(value);
            value = Math.Abs(value);

            long wholePart = (long)value;
            value -= wholePart;

            if (value < tolerance)
                return (sign * wholePart).ToString();

            long bestDen = 1;
            for (long den = 2; den <= 1000; den++)
            {
                long num = (long)Math.Round(value * den);
                if (Math.Abs(value - (double)num / den) < tolerance)
                {
                    bestDen = den;
                    break;
                }
            }
            long bestNum = (long)Math.Round(value * bestDen);
            long totalNum = sign * (wholePart * bestDen + bestNum);

            return $"{totalNum}/{bestDen}";
        }

        private void DisplayFinalResult()
        {
            if (solutionSteps.Count == 0) return;

            var lastTable = solutionSteps.Last();

            GroupBox resultGroup = new GroupBox
            {
                Header = "Результат",
                Margin = new Thickness(0, 20, 0, 10),
                Background = Brushes.LightGreen
            };

            TextBlock resultText = new TextBlock
            {
                Text = FormatFinalResult(lastTable),
                FontSize = 14,
                FontFamily = new FontFamily("Consolas"),
                Margin = new Thickness(10)
            };

            resultGroup.Content = resultText;
            pnlSolution.Children.Add(resultGroup);
        }

        private string FormatFinalResult(SimplexTable table)
        {
            string result = "";

            if (!table.IsOptimal)
            {
                result = "The problem does not have an optimal solution!\n\n";
                if (table.IsUnbounded)
                    result += "The function is unbounded on the set of feasible solutions.";
                else
                    result += "The set of feasible solutions is empty.";
                return result;
            }

            bool isInteger = rbGomori.IsChecked == true;
            result = $"Optimal {(isInteger ? "integer " : "")}solution found!\n\n";

            var solution = new Dictionary<string, double>();
            for (int i = 1; i <= model.VariablesCount; i++)
            {
                solution[$"x{i}"] = 0;
            }

            for (int i = 0; i < table.BasisVariables.Length - 1; i++)
            {
                string varName = table.BasisVariables[i];
                if (varName != null && varName.StartsWith("x"))
                {
                    solution[varName] = table.Table[i, 0];
                }
            }

            result += "Solution vector:\n";
            foreach (var sol in solution)
            {
                result += $"{sol.Key} = {ToFraction(sol.Value)}\n";
            }

            result += $"\nOptimal objective function value:\n";
            result += $"F = {ToFraction(table.ObjectiveValue)}\n";

            return result;
        }

        private void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    string[] lines = File.ReadAllLines(openFileDialog.FileName);
                    if (lines.Length < 2)
                    {
                        MessageBox.Show("Invalid file format.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    string[] dimensions = lines[0].Split(' ');
                    int variablesCount = int.Parse(dimensions[0]);
                    int constraintsCount = int.Parse(dimensions[1]);

                    txtVariablesCount.Text = variablesCount.ToString();
                    txtConstraintsCount.Text = constraintsCount.ToString();
                    GenerateInputFields();

                    string[] objCoeffsStr = lines[1].Split(' ');
                    var objCoeffs = objCoeffsStr.Select(double.Parse).ToArray();
                    for (int i = 0; i < objCoeffs.Length; i++)
                    {
                        var txtBox = (TextBox)pnlObjectiveCoeffs.Children
                            .OfType<TextBox>()
                            .FirstOrDefault(tb => tb.Name == $"txtObjCoeff{i}");
                        if (txtBox != null) txtBox.Text = objCoeffs[i].ToString();
                    }

                    for (int i = 0; i < constraintsCount; i++)
                    {
                        string[] constraintLine = lines[i + 2].Split(' ');
                        var constraintValues = constraintLine.Select(double.Parse).ToArray();
                        var constraintPanel = (StackPanel)pnlConstraints.Children[i];
                        for (int j = 0; j < variablesCount; j++)
                        {
                            var txtBox = (TextBox)constraintPanel.Children
                                .OfType<TextBox>()
                                .FirstOrDefault(tb => tb.Name == $"txtConstrCoeff{i}_{j}");
                            if (txtBox != null) txtBox.Text = constraintValues[j].ToString();
                        }

                        var txtRHS = (TextBox)constraintPanel.Children
                            .OfType<TextBox>()
                            .FirstOrDefault(tb => tb.Name == $"txtConstrRHS{i}");
                        if (txtRHS != null) txtRHS.Text = constraintValues[variablesCount].ToString();
                    }

                    btnSolve.IsEnabled = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error reading file: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void SaveFile_Click(object sender, RoutedEventArgs e)
        {
            // File operations implementation
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            pnlSolution.Children.Clear();
            currentStepIndex = 0;
            btnShowStep.IsEnabled = false;
            btnShowAll.IsEnabled = false;
            lblCurrentStep.Content = "";
            GenerateInputFields();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Розв'язувач задач лінійного програмування симплекс-методом\n\n" +
                           "Версія 1.0\n" +
                           "Програма дозволяє розв'язувати задачі лінійного програмування " +
                           "з покроковим відображенням симплекс-таблиць.",
                           "Про програму", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}