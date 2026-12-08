using System;
using TaskFlow.Models;

namespace TaskFlow.Services
{
    // Класс отвечает за основные действия с задачами и категориями.
    public class TaskManager
    {
        private AppData _data;

        public TaskManager(AppData data)
        {
            _data = data;
        }

        public int GetNextTaskId()
        {
            int maxId = 0;

            foreach (TaskItem task in _data.Tasks)
            {
                if (task.Id > maxId)
                maxId = task.Id;
            }

            return maxId + 1;
        }

        public int GetNextEventId()
        {
            int maxId = 0;

            foreach (CalendarEvent calendarEvent in _data.Events)
            {
                if (calendarEvent.Id > maxId)
                maxId = calendarEvent.Id;
            }

            return maxId + 1;
        }

        public int GetNextCategoryId()
        {
            int maxId = 0;

            foreach (Category category in _data.Categories)
            {
                if (category.Id > maxId)
                maxId = category.Id;
            }

            return maxId + 1;
        }

        public string GetCategoryName(int? categoryId)
        {
            foreach (Category category in _data.Categories)
            {
                if (category.Id == categoryId)
                return category.Name;
            }

            return "Без категории";
        }

        public void AddTask(string title, string priority, DateTime? deadline)
        {
            TaskItem task = new TaskItem();
            task.Id = GetNextTaskId();
            task.Title = title;
            task.Priority = priority;
            task.Deadline = deadline;
            task.Status = "Новая";
            task.CreatedAt = DateTime.Now;

            _data.Tasks.Add(task);
        }

        public void DeleteTask(TaskItem task)
        {
            _data.Tasks.Remove(task);
        }

        public void ChangeTaskStatus(TaskItem task, string status)
        {
            task.Status = status;
        }

        public void DeleteEvent(CalendarEvent calendarEvent)
        {
            _data.Events.Remove(calendarEvent);
        }

        public void DeleteCategory(Category category)
        {
            _data.Categories.Remove(category);

            // Если категория удалена, отвязываем от неё задачи.
            foreach (TaskItem task in _data.Tasks)
            {
                if (task.CategoryId == category.Id)
                task.CategoryId = null;
            }

            // Также отвязываем события.
            foreach (CalendarEvent calendarEvent in _data.Events)
            {
                if (calendarEvent.CategoryId == category.Id)
                calendarEvent.CategoryId = null;
            }
        }
    }
}
