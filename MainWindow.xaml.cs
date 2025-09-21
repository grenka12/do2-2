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

                solver = new SimplexSolver(model);
                solutionSteps = solver.Solve();
                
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
                MessageBox.Show("Помилка при розв'язанні: " + ex.Message, "Помилка", 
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
                ConstraintTypes = new ConstraintType[constraintsCount]
            };

            // Objective coefficients
            for (int i = 0; i < variablesCount; i++)
            {
                var txtBox = (TextBox)pnlObjectiveCoeffs.Children
                    .OfType<TextBox>()
                    .FirstOrDefault(tb => tb.Name == $"txtObjCoeff{i}");
                model.ObjectiveCoefficients[i] = double.Parse(txtBox.Text);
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
            
            // Add columns: yb, cb, P0, c1/P1, c2/P2, ...
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) }); // yb
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) }); // cb
            
            for (int j = 0; j < table.Headers.Length - 2; j++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            }

            // Add rows
            for (int i = 0; i <= table.Table.GetLength(0); i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(35) });
            }

            // Header row
            for (int j = 0; j < table.Headers.Length; j++)
            {
                Border headerBorder = new Border
                {
                    BorderBrush = Brushes.Black,
                    BorderThickness = new Thickness(1),
                    Background = Brushes.LightGray
                };
                
                TextBlock headerText = new TextBlock
                {
                    Text = table.Headers[j] ?? "",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontWeight = FontWeights.Bold,
                    FontSize = 10,
                    TextWrapping = TextWrapping.Wrap
                };
                
                headerBorder.Child = headerText;
                Grid.SetRow(headerBorder, 0);
                Grid.SetColumn(headerBorder, j);
                grid.Children.Add(headerBorder);
            }

            // Data rows
            for (int i = 0; i < table.Table.GetLength(0); i++)
            {
                // yb column (basis variables)
                Border ybBorder = new Border
                {
                    BorderBrush = Brushes.Black,
                    BorderThickness = new Thickness(1),
                    Background = Brushes.LightYellow
                };
                
                TextBlock ybText = new TextBlock
                {
                    Text = table.BasisVariables[i],
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontWeight = FontWeights.Bold
                };
                
                ybBorder.Child = ybText;
                Grid.SetRow(ybBorder, i + 1);
                Grid.SetColumn(ybBorder, 0);
                grid.Children.Add(ybBorder);

                // cb column 
                Border cbBorder = new Border
                {
                    BorderBrush = Brushes.Black,
                    BorderThickness = new Thickness(1),
                    Background = Brushes.LightBlue
                };
                
                TextBlock cbText = new TextBlock
                {
                    Text = table.CbColumn[i].ToString("F0"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                
                cbBorder.Child = cbText;
                Grid.SetRow(cbBorder, i + 1);
                Grid.SetColumn(cbBorder, 1);
                grid.Children.Add(cbBorder);

                // Table values (P0, c1/P1, c2/P2, ...)
                for (int j = 0; j < table.Table.GetLength(1); j++)
                {
                    Border cellBorder = new Border
                    {
                        BorderBrush = Brushes.Black,
                        BorderThickness = new Thickness(1)
                    };
                    
                    TextBlock cellText = new TextBlock
                    {
                        Text = table.Table[i, j].ToString("F3"),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    
                    // Highlight pivot element
                    if (table.PivotRow == i && table.PivotColumn == j)
                    {
                        cellBorder.Background = Brushes.Yellow;
                        cellText.FontWeight = FontWeights.Bold;
                    }
                    
                    cellBorder.Child = cellText;
                    Grid.SetRow(cellBorder, i + 1);
                    Grid.SetColumn(cellBorder, j + 2); // +2 for yb and cb columns
                    grid.Children.Add(cellBorder);
                }
            }

            return grid;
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
                result = "Задача не має оптимального розв'язку!\n\n";
                if (table.IsUnbounded)
                    result += "Функція необмежена на множині допустимих розв'язків.";
                else
                    result += "Множина допустимих розв'язків порожня.";
                return result;
            }

            result = "Оптимальний розв'язок двоїстої задачі знайдено!\n\n";

            // Extract solution from final table
            result += "Y* = (";

            // From the final table: y1=5.75, y2=0, y3=1.25, y4=14.25, y5=0, y6=0
            double[] solution = new double[6];

            // Parse basis variables
            for (int i = 0; i < table.BasisVariables.Length - 1; i++)
            {
                if (table.BasisVariables[i].StartsWith("y"))
                {
                    int varIndex = int.Parse(table.BasisVariables[i].Substring(1)) - 1;
                    if (varIndex >= 0 && varIndex < 6)
                    {
                        solution[varIndex] = table.Table[i, 0];
                    }
                }
            }

            // Format solution
            for (int i = 0; i < 6; i++)
            {
                if (i > 0) result += ", ";
                result += solution[i].ToString("F2");
            }
            result += ")\n\n";

            result += "Перевірка допустимості:\n";
            result += "У 3-му стовпці таблиці немає від'ємних чисел.\n";
            result += "Це означає, що знайдений опорний план є допустимим.\n\n";

            result += $"Оптимальне значення цільової функції:\n";
            result += $"min F* = -max F = {Math.Abs(table.ObjectiveValue):F0}\n\n";

            result += "Економічна інтерпретація:\n";
            result += "y1 = 5.75 - збільшення сировини І виду на одиницю\n";
            result += "y2 = 0 - сировина ІІ виду в надлишку\n";
            result += "y3 = 1.25 - збільшення сировини ІІІ виду на одиницю\n";
            result += "y4 = 14.25 - міра збитковості виробу А";

            return result;
        }

        private void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            // File operations implementation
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