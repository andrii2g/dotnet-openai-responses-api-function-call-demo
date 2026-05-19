# OpenAI Responses API Function Calling Demo

This is a .NET 10 demo that shows the OpenAI Responses API function-calling loop end to end.

The demo contains:

- A Minimal API that exposes a local tool endpoint at `POST /tools/shipping-quote`
- A console app that sends a prompt to the OpenAI Responses API
- A function tool definition named `get_shipping_quote`
- A follow-up request that sends `function_call_output` back to OpenAI using `previous_response_id`

The goal is to keep the flow easy to inspect, not to build a production agent framework.

## Prerequisites

- .NET 10 SDK
- An OpenAI API key

## Project Structure

```text
<repo-root>/
  OpenAI.FunctionToolDemo.slnx
  src/
    OpenAI.FunctionToolDemo.Api/
    OpenAI.FunctionToolDemo.Console/
```

For simplicity in this demo, the request/response DTOs used by both applications live under the API project in `OpenAI.FunctionToolDemo.Api/Contracts`.

## How It Works

1. Start the Minimal API locally.
2. Run the console app with `OPENAI_API_KEY` set.
3. The console app sends a first `POST /v1/responses` request with:
   - the user prompt
   - the `get_shipping_quote` tool definition
   - `tool_choice: "auto"`
   - `parallel_tool_calls: false`
   - `store: true`
4. If the model returns a `function_call`, the console app:
   - parses the JSON arguments
   - calls `POST http://localhost:5288/tools/shipping-quote`
   - captures the local JSON response
5. The console app sends a follow-up `POST /v1/responses` request using:
   - `previous_response_id`
   - one or more `function_call_output` items
6. The console app prints the final model answer.

## Run the Minimal API

Terminal 1:

```bash
dotnet run --project src/OpenAI.FunctionToolDemo.Api
```

Expected local URL:

```text
http://localhost:5288
```

## Run the Console App

Terminal 2:

```bash
export OPENAI_API_KEY="your-api-key"
dotnet run --project src/OpenAI.FunctionToolDemo.Console
```

PowerShell:

```powershell
$env:OPENAI_API_KEY = "your-api-key"
dotnet run --project src/OpenAI.FunctionToolDemo.Console
```

Optional environment variables:

```bash
export OPENAI_MODEL="gpt-5"
export TOOL_API_BASE_URL="http://localhost:5288"
```

PowerShell:

```powershell
$env:OPENAI_MODEL = "gpt-5"
$env:TOOL_API_BASE_URL = "http://localhost:5288"
```

## Environment Variables

| Variable | Required | Default | Purpose |
| --- | --- | --- | --- |
| `OPENAI_API_KEY` | Yes | none | OpenAI API key |
| `OPENAI_MODEL` | No | `gpt-5` | Model used for the demo |
| `TOOL_API_BASE_URL` | No | `http://localhost:5288` | Base URL of the local Minimal API |

If `OPENAI_API_KEY` is missing, the console app exits with:

```text
ERROR: OPENAI_API_KEY environment variable is required.
```

## Local Tool Endpoint

The local API exposes:

- `GET /health`
- `POST /tools/shipping-quote`

Example request:

```json
{
  "originCity": "Lviv",
  "destinationCity": "Kyiv",
  "weightKg": 2.5,
  "speed": "Express"
}
```

Example response:

```json
{
  "originCity": "Lviv",
  "destinationCity": "Kyiv",
  "weightKg": 2.5,
  "speed": "Express",
  "basePrice": 60.00,
  "weightPrice": 30.00,
  "speedSurcharge": 45.00,
  "totalPrice": 135.00,
  "currency": "UAH",
  "estimatedDays": 1,
  "explanation": "Express delivery from Lviv to Kyiv for 2.5 kg: base 60.00 UAH + weight 30.00 UAH + express surcharge 45.00 UAH."
}
```

## Expected Console Output

The exact final answer varies because it is model-generated, but the console output follows this shape:

```text
OpenAI Responses API Function Calling Demo
Model: gpt-5
Tool API: http://localhost:5288/

User request:
I need to send a 2.5 kg package from Lviv to Kyiv with express delivery. Please estimate the shipping quote and explain the result briefly.

Sending first Responses API request...

Function call requested:
- name: get_shipping_quote
- call_id: call_...
- arguments: {"originCity":"Lviv","destinationCity":"Kyiv","weightKg":2.5,"speed":"Express"}

Calling local tool endpoint:
POST http://localhost:5288/tools/shipping-quote

Tool result:
{"originCity":"Lviv","destinationCity":"Kyiv","weightKg":2.5,"speed":"Express","basePrice":60.00,"weightPrice":30.00,"speedSurcharge":45.00,"totalPrice":135.00,"currency":"UAH","estimatedDays":1,"explanation":"Express delivery from Lviv to Kyiv for 2.5 kg: base 60.00 UAH + weight 30.00 UAH + express surcharge 45.00 UAH."}

Sending function_call_output back to OpenAI using previous_response_id...

Final answer:
The express quote from Lviv to Kyiv for a 2.5 kg package is 135.00 UAH. Delivery is estimated at 1 day.
```

## Manual Verification

Start the API:

```bash
dotnet run --project src/OpenAI.FunctionToolDemo.Api
```

Health check:

```bash
curl http://localhost:5288/health
```

Expected:

```json
{"status":"ok","service":"OpenAI.FunctionToolDemo.Api"}
```

Successful quote check:

```bash
curl -X POST http://localhost:5288/tools/shipping-quote \
  -H "Content-Type: application/json" \
  -d '{"originCity":"Lviv","destinationCity":"Kyiv","weightKg":2.5,"speed":"Express"}'
```

Expected total:

```json
"totalPrice":135.00
```

Validation check:

```bash
curl -X POST http://localhost:5288/tools/shipping-quote \
  -H "Content-Type: application/json" \
  -d '{"originCity":"Lviv","destinationCity":"Kyiv","weightKg":2.5,"speed":"Overnight"}'
```

Expected:

```json
{
  "error": "Validation failed.",
  "details": [
    "Speed must be Standard or Express."
  ]
}
```

## Troubleshooting

`ERROR: OPENAI_API_KEY environment variable is required.`

- Set `OPENAI_API_KEY` before running the console app.

`ERROR: Could not call local tool API at http://localhost:5288.`

- Start the Minimal API first.
- Confirm the API is listening on `http://localhost:5288`.
- If needed, set `TOOL_API_BASE_URL` explicitly.

`ERROR: OpenAI Responses API request failed.`

- Check the printed HTTP status code and body.
- Verify that the API key is valid.
- Verify outbound network access to `https://api.openai.com`.

The console app prints a warning about an ignored `function_call` item.

- The model returned a malformed `function_call` item missing one of:
  - `id`
  - `call_id`
  - `name`
  - `arguments`

The tool loop exceeded 3 rounds.

- The demo guards against infinite loops.
- Inspect the prompt and the model output to see why it kept requesting tools.

## Notes

- The follow-up Responses API request uses `previous_response_id` rather than replaying the original prompt and prior output items manually.
- The tool result is sent back to OpenAI as a JSON string inside `function_call_output.output`.
- This repository is a local demo and intentionally does not include tests, retries, authentication, or Docker support.
