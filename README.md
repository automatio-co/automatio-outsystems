# Automatio for OutSystems Developer Cloud

An external library for ODC. It lets an app hand a task to an [Automatio](https://automatio.ai) agent, search the web, read web pages and take screenshots. You write the task in plain words. The agent opens pages in a real browser, does research, writes and runs code, and brings back the finished result.

| Server action | Inputs | Gives back |
| --- | --- | --- |
| **StartTask** | ApiKey, Goal, Reference (optional), ContinueTaskId (optional) | The task at once, with its TaskId |
| **GetTask** | ApiKey, TaskId, WaitSeconds (optional, at most 60) | Status, Answer, Note, CreditsSpent, Link |
| **SearchWeb** | ApiKey, Query, Country (optional) | A list of results with Title, Url and Description |
| **ReadPage** | ApiKey, Url | Title, Url and the text of the page as Markdown |
| **TakeScreenshot** | ApiKey, Url, FullPage (optional) | The picture as binary data |

## Set up

1. Install **Automatio** from Forge in the ODC Portal. Or build the library with `./build.sh` and upload `out/Automatio.zip` under Integrate > External Logic.
2. Create an API key at [automatio.ai/integrations](https://automatio.ai/integrations?tab=api-keys). Tick **Agent runs** for tasks, and then **Data tools** below it for searching, reading and screenshots.
3. In ODC Studio, add a setting of the type Secret to your app, for example `AutomatioApiKey`, and enter the key in the ODC Portal for each stage.
4. Add the server actions of the library to your app and pass the setting as `ApiKey`.

## Use it

A task takes from some seconds to many minutes, longer than one server request may last. So start it, store the `TaskId` in an entity, and look at it from a timer:

1. `StartTask` with the goal, for example "Open example.com and tell me the heading of the page". Use the id of your record as `Reference`: a second start with the same reference returns the first task and does not start another one.
2. In a timer, call `GetTask` for each stored `TaskId`. When `Status` is no longer `running`, store `Answer`.

`Status` is `running`, `completed`, `failed`, `cancelled` or `awaiting_input`. The last one means that the agent has a question: open `Link` to answer it. `Note` says why an answer is missing or not complete.

When you use `WaitSeconds` on a screen, raise the Server Request Timeout of the action that calls it above that number.

When Automatio refuses a call, the action raises an exception with the reason, for example that the API key is wrong. The library tries again by itself when the service is busy, and it never starts a task twice.

## Good to know

- You need an Automatio account. A new account starts with 1,000 free credits, no card needed. Each call uses credits. Prices: [automatio.ai/pricing](https://automatio.ai/pricing).
- The library sends what you hand over (the task, the search, the address of the page) to automatio.ai and to no other service.
- The answers are written by an AI and can be wrong or incomplete.
- Only public web pages can be read and pictured with ReadPage and TakeScreenshot.

## Work on it

`dotnet test test` runs the tests without a network. With `AUTOMATIO_API_KEY` set, the live tests call the real service and use credits.

Help: support@automatio.ai or an [issue](https://github.com/automatio-co/automatio-outsystems/issues). MIT License. Automatio is not affiliated with OutSystems.
