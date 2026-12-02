using System;
using System.IO;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;
using TaskFlow.Models;
namespace TaskFlow.Services;
public class AppData
{
 public List<TaskItem> Tasks { get; set; }=new();
 public List<CalendarEvent> Events { get; set; }=new();
 public List<Category> Categories { get; set; }=new();
 public List<NotificationItem> Notifications { get; set; }=new();
 public AppSettings Settings { get; set; }=new();
}
public static class TaskStorageService
{
 private static readonly string LegacyFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TaskFlow","taskflow.json");
 public static AppData Load()
 {
  using var db=new TaskFlowDbContext();db.Database.EnsureCreated();
  if(!db.Tasks.Any()&&!db.Events.Any()&&File.Exists(LegacyFile))
  {
   try{var old=JsonSerializer.Deserialize<AppData>(File.ReadAllText(LegacyFile));if(old!=null){db.Tasks.AddRange(old.Tasks);db.Events.AddRange(old.Events);db.Categories.AddRange(old.Categories);db.Notifications.AddRange(old.Notifications);old.Settings.Id=1;db.Settings.Add(old.Settings);db.SaveChanges();}}catch{}
  }
  return new AppData{Tasks=db.Tasks.AsNoTracking().ToList(),Events=db.Events.AsNoTracking().ToList(),Categories=db.Categories.AsNoTracking().ToList(),Notifications=db.Notifications.AsNoTracking().ToList(),Settings=db.Settings.AsNoTracking().FirstOrDefault()??new AppSettings()};
 }
 public static void Save(AppData data)
 {
  using var db=new TaskFlowDbContext();db.Database.EnsureCreated();
  db.Tasks.ExecuteDelete();db.Events.ExecuteDelete();db.Categories.ExecuteDelete();db.Notifications.ExecuteDelete();db.Settings.ExecuteDelete();
  db.Tasks.AddRange(data.Tasks);db.Events.AddRange(data.Events);db.Categories.AddRange(data.Categories);db.Notifications.AddRange(data.Notifications);data.Settings.Id=1;db.Settings.Add(data.Settings);db.SaveChanges();
 }
}
