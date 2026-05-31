int[,] dense =
{
    {0, 0, -4},
    {3, 0, 0},
    {0, 0, 0}
};

PrintDense("Исходная матрица", dense);

DenseToCOO(dense, out int[] cooRows, out int[] cooColumns, out int[] cooData);
PrintArray("COO rows", cooRows);
PrintArray("COO columns", cooColumns);
PrintArray("COO data", cooData);
PrintDense("COO -> Dense", COOToDense(cooRows, cooColumns, cooData, dense.GetLength(0), dense.GetLength(1)));
Console.WriteLine($"COO эффективен: {IsCOOEffective(dense)}");
Console.WriteLine();

DenseToLIL(dense, out int[][] lilColumns, out int[][] lilData);
PrintJaggedArray("LIL columns", lilColumns);
PrintJaggedArray("LIL data", lilData);
PrintDense("LIL -> Dense", LILToDense(lilColumns, lilData, dense.GetLength(0), dense.GetLength(1)));
Console.WriteLine($"LIL эффективен: {IsLILEffective(dense)}");
Console.WriteLine();

DenseToCSR(dense, out int[] csrData, out int[] csrIndices, out int[] csrIndexPointers);
PrintArray("CSR data", csrData);
PrintArray("CSR indices", csrIndices);
PrintArray("CSR index pointers", csrIndexPointers);
PrintDense("CSR -> Dense", CSRToDense(csrData, csrIndices, csrIndexPointers, dense.GetLength(1)));
Console.WriteLine($"CSR эффективен: {IsCSREffective(dense)}");

static void DenseToCOO(int[,] dense, out int[] rows, out int[] columns, out int[] data)
{
    int nonZeroCount = CountNonZero(dense);
    rows = new int[nonZeroCount];
    columns = new int[nonZeroCount];
    data = new int[nonZeroCount];

    int index = 0;
    for (int i = 0; i < dense.GetLength(0); i++)
    {
        for (int j = 0; j < dense.GetLength(1); j++)
        {
            if (dense[i, j] == 0)
            {
                continue;
            }

            rows[index] = i;
            columns[index] = j;
            data[index] = dense[i, j];
            index++;
        }
    }
}

static int[,] COOToDense(int[] rows, int[] columns, int[] data, int rowCount, int columnCount)
{
    if (rows.Length != columns.Length || rows.Length != data.Length)
    {
        throw new ArgumentException("Массивы COO должны иметь одинаковую длину.");
    }

    int[,] dense = new int[rowCount, columnCount];
    for (int i = 0; i < data.Length; i++)
    {
        ValidatePosition(rows[i], columns[i], rowCount, columnCount);
        dense[rows[i], columns[i]] = data[i];
    }

    return dense;
}

static bool IsCOOEffective(int[,] dense)
{
    int rowCount = dense.GetLength(0);
    int columnCount = dense.GetLength(1);
    int nonZeroCount = CountNonZero(dense);

    return nonZeroCount < rowCount * columnCount / 3.0;
}

static void DenseToLIL(int[,] dense, out int[][] columns, out int[][] data)
{
    int rowCount = dense.GetLength(0);
    int columnCount = dense.GetLength(1);
    columns = new int[rowCount][];
    data = new int[rowCount][];

    for (int i = 0; i < rowCount; i++)
    {
        int rowNonZeroCount = 0;
        for (int j = 0; j < columnCount; j++)
        {
            if (dense[i, j] != 0)
            {
                rowNonZeroCount++;
            }
        }

        columns[i] = new int[rowNonZeroCount];
        data[i] = new int[rowNonZeroCount];

        int index = 0;
        for (int j = 0; j < columnCount; j++)
        {
            if (dense[i, j] == 0)
            {
                continue;
            }

            columns[i][index] = j;
            data[i][index] = dense[i, j];
            index++;
        }
    }
}

static int[,] LILToDense(int[][] columns, int[][] data, int rowCount, int columnCount)
{
    if (columns.Length != rowCount || data.Length != rowCount)
    {
        throw new ArgumentException("Количество строк LIL не совпадает с размером матрицы.");
    }

    int[,] dense = new int[rowCount, columnCount];
    for (int i = 0; i < rowCount; i++)
    {
        if (columns[i].Length != data[i].Length)
        {
            throw new ArgumentException("В каждой строке LIL массивы индексов и значений должны иметь одинаковую длину.");
        }

        for (int j = 0; j < data[i].Length; j++)
        {
            ValidatePosition(i, columns[i][j], rowCount, columnCount);
            dense[i, columns[i][j]] = data[i][j];
        }
    }

    return dense;
}

static bool IsLILEffective(int[,] dense)
{
    int rowCount = dense.GetLength(0);
    int columnCount = dense.GetLength(1);
    int nonZeroCount = CountNonZero(dense);

    return nonZeroCount < rowCount * columnCount / 2.0;
}

static void DenseToCSR(int[,] dense, out int[] data, out int[] indices, out int[] indexPointers)
{
    int rowCount = dense.GetLength(0);
    int columnCount = dense.GetLength(1);
    int nonZeroCount = CountNonZero(dense);
    data = new int[nonZeroCount];
    indices = new int[nonZeroCount];
    indexPointers = new int[rowCount + 1];

    int index = 0;
    for (int i = 0; i < rowCount; i++)
    {
        indexPointers[i] = index;
        for (int j = 0; j < columnCount; j++)
        {
            if (dense[i, j] == 0)
            {
                continue;
            }

            data[index] = dense[i, j];
            indices[index] = j;
            index++;
        }
    }

    indexPointers[rowCount] = index;
}

static int[,] CSRToDense(int[] data, int[] indices, int[] indexPointers, int columnCount)
{
    if (data.Length != indices.Length)
    {
        throw new ArgumentException("Массивы CSR data и indices должны иметь одинаковую длину.");
    }

    if (indexPointers.Length == 0)
    {
        throw new ArgumentException("Массив index pointers не может быть пустым.");
    }

    int rowCount = indexPointers.Length - 1;
    int[,] dense = new int[rowCount, columnCount];

    for (int i = 0; i < rowCount; i++)
    {
        int start = indexPointers[i];
        int end = indexPointers[i + 1];
        if (start < 0 || end < start || end > data.Length)
        {
            throw new ArgumentException("Некорректные указатели строк CSR.");
        }

        for (int j = start; j < end; j++)
        {
            ValidatePosition(i, indices[j], rowCount, columnCount);
            dense[i, indices[j]] = data[j];
        }
    }

    return dense;
}

static bool IsCSREffective(int[,] dense)
{
    int rowCount = dense.GetLength(0);
    int columnCount = dense.GetLength(1);
    int nonZeroCount = CountNonZero(dense);

    return 2 * nonZeroCount + rowCount + 1 < rowCount * columnCount;
}

static int CountNonZero(int[,] dense)
{
    int count = 0;
    for (int i = 0; i < dense.GetLength(0); i++)
    {
        for (int j = 0; j < dense.GetLength(1); j++)
        {
            if (dense[i, j] != 0)
            {
                count++;
            }
        }
    }

    return count;
}

static void ValidatePosition(int row, int column, int rowCount, int columnCount)
{
    if (row < 0 || row >= rowCount || column < 0 || column >= columnCount)
    {
        throw new ArgumentOutOfRangeException(nameof(row), "Индекс элемента выходит за границы матрицы.");
    }
}

static void PrintDense(string title, int[,] dense)
{
    Console.WriteLine(title);
    for (int i = 0; i < dense.GetLength(0); i++)
    {
        for (int j = 0; j < dense.GetLength(1); j++)
        {
            Console.Write($"{dense[i, j],4}");
        }

        Console.WriteLine();
    }

    Console.WriteLine();
}

static void PrintArray(string title, int[] array)
{
    Console.WriteLine($"{title}: [{string.Join(", ", array)}]");
}

static void PrintJaggedArray(string title, int[][] array)
{
    Console.WriteLine(title);
    for (int i = 0; i < array.Length; i++)
    {
        Console.WriteLine($"{i}: [{string.Join(", ", array[i])}]");
    }
}
