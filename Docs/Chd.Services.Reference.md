# Chd.Services Reference

Detailed reference for [Chd.Services](https://www.nuget.org/packages/Chd.Services/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.Services.svg)](https://www.nuget.org/packages/Chd.Services/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.Services.svg)](https://www.nuget.org/packages/Chd.Services/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

## Table of Contents

- [About](#-about-)
- [Getting Started](#-getting-started-)
- [Usage](#usage-)
- [Authors](#️-authors-)
- [Acknowledgments](#acknowledgements-)

## 🧐 About 

Cron syntax is used to schedule when jobs should run.
You may need to use a cron syntax string to create a pipeline schedule, or to prevent unintentional releases by setting a deploy freeze.

## 🚀 Getting Started 
Before setting up cron jobs, you must understand cron’s syntax and formatting to ensure the script runs properly. The [crontab syntax](https://www.hostinger.com/tutorials/crontab-syntax) consists of five fields with the following possible values:

*   **Minute.** The minute of the hour the command will run, ranging from **0-59**.
    
*   **Hour.** The hour the command will run, ranging from **0-23** in a 24-hour notation.
    
*   **Day of the month**. The date of the month the user wants the command to run, ranging from **1-31**.
    
*   **Month**. The month that the user wants the command to run. It ranges from **1-12**, representing January until December.
    
*   **Day of the week.** The day of the week for a command to run, ranging from **0-6**. The value represents Sunday-Saturday. In some systems, the value 7 represents Sunday.

In addition to the syntax, you must understand the cron job operators to modify the value in each field. You must properly use these operators in all crontab files to ensure your commands run:

*   **Asterisk (\*)**. This operator signifies all possible values in a field. For example, write an asterisk in the **Minute** field to make the cron job run every minute.
    
*   **Comma (,)**. An operator for listing multiple values. For example, writing **1,5** in the **day-of-week** field will schedule the job to run every Monday and Friday.
    
*   **Hyphen (-)**. Users can determine a range of values. Write **6-9** in the **Month** field to set up a cron job from June to September.
    
*   **Separator (/)**. This separator divides a value. If you want to run a script every twelve hours, write **\*/12** in the **Hour** field.
    
*   **Last** **(L)**. Users can use this operator in the **day-of-month** and **day-of-week** fields. For example, writing **3L** in the **day-of-week** field means the last Wednesday of the month.
    
*   **Weekday** **(W)**. An operator that determines the closest weekday from a given time. For example, if the **1st** of a month is a Saturday, writing **1W** in the **day-of-month** field will run the command on **Monday the** **3rd**.
    
*   **Hash** **(#).** An operator for the **day-of-week** field that determines a specific day of the month, using a number between **1** to **5**. For instance, **1#2** means the second Monday of the month.
    
*   **Question mark** **(?)**. This operator inputs **no specific value** for the **day-of-month** and **day-of-week** fields. It’s typically replaced with the cron daemon start-up time.
--------------

A CRON expression is a string representing the schedule for a particular command to execute.  The parts of a CRON schedule are as follows:

    *    *    *    *    *    *
    -    -    -    -    -    -
    |    |    |    |    |    |
    |    |    |    |    |    + year [optional]
    |    |    |    |    +----- day of week (0 - 7) (Sunday=0 or 7)
    |    |    |    +---------- month (1 - 12)
    |    |    +--------------- day of month (1 - 31)
    |    +-------------------- hour (0 - 23)
    +------------------------- min (0 - 59)

Chd.Services parses expressions with [Cronos](https://github.com/HangfireIO/Cronos). The default format is `CronFormat.Standard`: five fields, minute, hour, day of month, month and day of week. There is no year field. With `CronFormat.IncludeSeconds` the expression has a seconds field at the beginning instead.

## Usage 

## Create Cron Job Service Class

We need a class created by inheriting from the "CronJobService" class.

```csharp
using Chd.Services.Attributes;
using Chd.Services.HostedServices;

   [CronJob("*/1 * * * *")]  //once a minute
    public class SampleCronJobService : CronJobService
    {
        public override void Run(CancellationToken cancellationToken)
        {
         //Write code here
        }
    }
```

## Injection Service To Application

We need to inject the class we created above into the application. In this way, our service is ready.

```csharp
             var builder = WebApplication.CreateBuilder(args);
             builder.Services.AddCronJobService<SampleCronJobService>();
```
After running the application, the service's "Run" method work once a minute.

Instead of the `[CronJob]` attribute, the schedule can be given when the service is registered. `AddCronJobService<T>` then has an overload that takes an `Action<ICronConfiguration<T>>`, where you set `CronExpression`, `TimeZoneInfo` and `CronFormat` (default `CronFormat.Standard`). In that case the service class needs a constructor that takes `ICronConfiguration<T>` and passes the expression and time zone to the base constructor:

```csharp
public class SampleCronJobService : CronJobService
{
    public SampleCronJobService(ICronConfiguration<SampleCronJobService> cronConfiguration)
        : base(cronConfiguration.CronExpression, cronConfiguration.TimeZoneInfo)
    {
    }

    public override void Run(CancellationToken cancellationToken)
    {
        //Write code here
    }
}

builder.Services.AddCronJobService<SampleCronJobService>(options =>
{
    options.CronExpression = "*/1 * * * *";
    options.TimeZoneInfo = TimeZoneInfo.Local;
});
```

## ✍️ Authors 

- [@yoldasmehmet](https://github.com/yoldasmehmet) - Idea & Initial work

See also the list of [contributors](https://www.nuget.org/profiles/mehmetyoldas) who participated in this project.

## Acknowledgements 

