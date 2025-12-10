using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Делегат для сравнения элементов в очереди
public delegate int PriorityQueueComparer<T>(T x, T y);

public class Request
{
    public int Priority { get; set; }//приоритет заявки (1-5)
    public int RequestNumber { get; set; }//уникальный номер заявки
    public int StepAdded { get; set; }//шаг, на котором заявка добавлена
    public int StepRemoved { get; set; }//шаг, на котором заявка удалена

    public Request(int priority, int requestNumber, int stepAdded)
    {
        Priority = priority;
        RequestNumber = requestNumber;
        StepAdded = stepAdded;
        StepRemoved = -1; //заявка еще не обработана
    }

    // Время ожидания заявки в очереди
    public int WaitTime => StepRemoved - StepAdded;
}

// Компаратор для сравнения заявок
public class RequestComparer
{
    // Сравнение по убыванию приоритета, при равном приоритете - по времени добавления
    public static int Compare(Request x, Request y)
    {
        int priorityCompare = y.Priority.CompareTo(x.Priority); 
        if (priorityCompare == 0)
        {
            return x.StepAdded.CompareTo(y.StepAdded); 
        }
        return priorityCompare;
    }
}

// Пользовательская реализация приоритетной очереди
public class MyPriorityQueue<T>
{
    private T[] queue;                         
    private int size;                           
    private PriorityQueueComparer<T> comparator; 
    private StreamWriter logWriter;             

    public MyPriorityQueue(PriorityQueueComparer<T> comparer = null)
    {
        queue = new T[11]; 
        size = 0;
        comparator = comparer ?? GetDefaultComparer();
        InitializeLogWriter(); // Инициализация логгера
    }

    // Инициализация логгера для записи в файл log.txt
    private void InitializeLogWriter()
    {
        try
        {
            logWriter = new StreamWriter("log.txt", false);
            logWriter.AutoFlush = true; 
        }
        catch (Exception)
        {
            logWriter = null; 
        }
    }

    // Запись действия в лог
    public void Log(string action, Request request, int step)
    {
        if (logWriter != null && request != null)
        {
            logWriter.WriteLine($"{action} {request.RequestNumber} {request.Priority} {step}");
        }
    }

    // Закрытие логгера
    public void CloseLog()
    {
        logWriter?.Close();
    }

    // Добавление элемента в очередь
    public void Add(T e)
    {
        if (size >= queue.Length)
        {
            ResizeArray(); 
        }

        queue[size] = e;
        SiftUp(size);
        size++;
    }

    // Проверка пустоты очереди
    public bool IsEmpty()
    {
        return size == 0;
    }

    // Извлечение элемента с наивысшим приоритетом
    public T Poll()
    {
        if (size == 0)
            return default(T);

        T result = queue[0]; 
        RemoveAt(0); 
        return result;
    }

    // Получение текущего размера
    public int Size()
    {
        return size;
    }

    // Увеличение размера массива
    private void ResizeArray()
    {
        int newCapacity = queue.Length < 64 ? queue.Length * 2 : queue.Length + (queue.Length / 2);
        if (newCapacity < 0)
        {
            newCapacity = int.MaxValue;
        }

        T[] newQueue = new T[newCapacity];
        Array.Copy(queue, newQueue, size);
        queue = newQueue;
    }

    // Подъем элемента на правильную позицию в куче
    private void SiftUp(int index)
    {
        T value = queue[index];
        while (index > 0)
        {
            int parentIndex = (index - 1) / 2; 
            T parent = queue[parentIndex];

            if (comparator(value, parent) >= 0)
                break;

            queue[index] = parent;
            index = parentIndex;
        }
        queue[index] = value;
    }

    // Опускание элемента на правильную позицию в куче
    private void SiftDown(int index)
    {
        T value = queue[index];
        int half = size / 2; 

        while (index < half)
        {
            int childIndex = (index * 2) + 1; 
            T child = queue[childIndex];
            int rightChildIndex = childIndex + 1; 

            // Выбор меньшего потомка
            if (rightChildIndex < size && comparator(queue[rightChildIndex], child) < 0)
            {
                childIndex = rightChildIndex;
                child = queue[childIndex];
            }

            if (comparator(value, child) <= 0)
                break; 

            queue[index] = child;
            index = childIndex;
        }
        queue[index] = value;
    }

    // Удаление элемента по индексу
    private void RemoveAt(int index)
    {
        queue[index] = queue[size - 1];
        queue[size - 1] = default(T); 
        size--;

        if (index < size)
        {
            SiftDown(index); 
        }
    }

    // Получение компаратора по умолчанию
    private PriorityQueueComparer<T> GetDefaultComparer()
    {
        return (x, y) =>
        {
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            return Comparer<T>.Default.Compare(x, y);
        };
    }
}

class Program
{
    static void Main()
    {
        Console.Write("Введите количество шагов N: ");
        int N = int.Parse(Console.ReadLine());

        Random random = new Random();
        int requestCounter = 1; // Счетчик номеров заявок
        List<Request> allRequests = new List<Request>(); // Все созданные заявки
        Request maxWaitRequest = null; // Заявка с максимальным временем ожидания

        // Создание очереди с компаратором для заявок
        MyPriorityQueue<Request> queue = new MyPriorityQueue<Request>((x, y) => RequestComparer.Compare(x, y));

        // Основной цикл шагов 1..N
        for (int step = 1; step <= N; step++)
        {
            // Генерация заявок (от 1 до 10 на шаг)
            int requestsToGenerate = random.Next(1, 11);

            // Добавление заявок
            for (int i = 0; i < requestsToGenerate; i++)
            {
                int priority = random.Next(1, 6); // Приоритет 1-5
                Request request = new Request(priority, requestCounter, step);
                queue.Add(request);
                queue.Log("ADD", request, step);
                allRequests.Add(request);
                requestCounter++;
            }

            // Обработка одной заявки с наивысшим приоритетом
            if (!queue.IsEmpty())
            {
                Request removed = queue.Poll();
                removed.StepRemoved = step;
                queue.Log("REMOVE", removed, step);

                // Обновление заявки с максимальным временем ожидания
                if (maxWaitRequest == null || removed.WaitTime > maxWaitRequest.WaitTime)
                {
                    maxWaitRequest = removed;
                }
            }
        }

        // Дополнительные шаги до опустошения очереди
        int additionalStep = N + 1;
        while (!queue.IsEmpty())
        {
            Request removed = queue.Poll();
            removed.StepRemoved = additionalStep;
            queue.Log("REMOVE", removed, additionalStep);

            if (maxWaitRequest == null || removed.WaitTime > maxWaitRequest.WaitTime)
            {
                maxWaitRequest = removed;
            }
            additionalStep++;
        }

        // Закрываем логгер
        queue.CloseLog();

        // Вывод результатов
        Console.WriteLine($"\nВсего заявок: {allRequests.Count}");
        Console.WriteLine($"Максимальное время ожидания: {maxWaitRequest?.WaitTime}");
        if (maxWaitRequest != null)
        {
            Console.WriteLine($"Заявка с максимальным временем ожидания:");
            Console.WriteLine($"Номер: {maxWaitRequest.RequestNumber}, " +
                            $"Приоритет: {maxWaitRequest.Priority}, " +
                            $"Добавлена на шаге: {maxWaitRequest.StepAdded}, " +
                            $"Удалена на шаге: {maxWaitRequest.StepRemoved}");
        }

        Console.WriteLine("\nЛог записан в файл log.txt");
        Console.ReadKey();
    }
}