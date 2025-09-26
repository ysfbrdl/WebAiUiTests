# Web AI UI Tests: An AI-Powered, Codeless Test Automation Framework

## Overview

This project revolutionizes UI test automation by leveraging the power of Large Language Models (LLMs) like OpenAI's GPT series. Instead of writing complex code and dealing with fragile selectors, this framework allows you to define test scenarios in plain, natural language within a simple YAML file.

The system translates these high-level instructions into concrete browser actions using Playwright, offering a seamless, intuitive, and highly adaptable testing experience. Its core philosophy is to make test creation accessible to everyone, from developers to manual QAs and business analysts.

## Key Features

-   **Natural Language Testing**: Write test steps in plain English, such as `"login with standard_user and go to the products page"`.
-   **Codeless by Design**: No need to write C# or JavaScript for your tests. Define everything in a human-readable `scenarios.yaml` file.
-   **AI-Powered DOM Analysis**: Utilizes an LLM to dynamically understand user instructions and interact with the web page's DOM, reducing the reliance on hardcoded selectors.
-   **Smart Caching (`Record` & `Replay` Modes)**: A powerful caching mechanism saves the AI-generated action plans.
    -   The first run (`Record` mode) consults the LLM to create a plan.
    -   Subsequent runs (`Replay` mode) execute the saved plan, drastically reducing token costs and increasing execution speed.
-   **API Integration**: Capable of making API calls as part of a test scenario to set up test data or validate backend states.
-   **Robust Tech Stack**: Built with modern and reliable technologies, including .NET 8 and Microsoft Playwright.

## Prerequisites

Before you begin, ensure you have the following installed:

-   [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or later)
-   An active **OpenAI API Key**

## Setup and Configuration

1.  **Clone the repository:**
    ```bash
    git clone <your-repository-url>
    cd WebAiUiTests
    ```

2.  **Set Environment Variable:**
    The framework requires your OpenAI API Key to be set as an environment variable.

    *   **Windows (Command Prompt):**
        ```cmd
        set OPENAI_API_KEY="your_api_key_here"
        ```
    *   **Windows (PowerShell):**
        ```powershell
        $env:OPENAI_API_KEY="your_api_key_here"
        ```
    *   **macOS/Linux:**
        ```bash
        export OPENAI_API_KEY="your_api_key_here"
        ```

3.  **Configure Application URL:**
    Open the `Cli/appsettings.json` file and set the `BaseUrl` to the root URL of the web application you want to test.

    ```json
    {
      "Playwright": {
        "BaseUrl": "https://www.saucedemo.com/",
        "Headless": false,
        "DefaultTimeoutMs": 30000
      }
    }
    ```

4.  **Install Playwright Browsers:**
    The first time you run the project, Playwright will automatically download the necessary browser binaries.

## How to Run Tests

All tests are executed via the command-line interface.

```bash
dotnet run --project ./Cli -- run --suite "Smoke" --mode "Record"
```

### Command Options:

-   `--suite <SUITE_NAME>`: Specifies the test suite to run (e.g., `Smoke`, `Regression`). This corresponds to the `suite` tag in your scenario definitions. The default is `Smoke`.
-   `--mode <MODE>`: Defines the execution mode.
    -   `Record`: (Default) Executes the test steps. For each step, it asks the LLM to generate an action plan, saves it locally, and then runs it. Use this for the first run of a new or modified test.
    -   `Replay`: Executes the test using previously saved action plans from a `Record` run. This mode is fast and **consumes no LLM tokens**.

## How to Write Scenarios

Test scenarios are defined in the `Suites/scenarios.yaml` file. The structure is simple and designed for readability.

### Example Scenario:

```yaml
# Suites/scenarios.yaml

- name: NL - Login and Add Backpack
  suite: [Smoke]
  steps:
    - "login with standard_user and go to the products page"
    - "add the backpack to cart and open the cart"
  assertions:
    - "URL should contain '/cart.html'"
    - "Expect to see text 'Your Cart'"

- name: Add To Cart (Regression)
  suite: [Regression]
  preconditions:
    - "Open '/'"
    - "Type 'standard_user' into [data-test=username]"
    - "Type secret('$env:SAUCE_PASSWORD') into [data-test=password]"
    - "Click [data-test=login-button]"
  steps:
    - "Click [data-test=add-to-cart-sauce-labs-backpack]"
    - "Click .shopping_cart_link"
  assertions:
    - "URL should contain '/cart.html'"
    - "Expect to see text 'Your Cart'"
```

-   **`name`**: A descriptive name for the test scenario.
-   **`suite`**: A list of suites this scenario belongs to.
-   **`steps`**: A list of actions to perform, written in natural language.
-   **`assertions`**: A list of conditions to verify at the end of the test.
