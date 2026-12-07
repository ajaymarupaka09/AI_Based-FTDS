# AI-Based Fraud Transaction Detection System (FTDS)

A Windows Forms (.NET 8 + C# + ML.NET) banking-style desktop prototype for analyzing financial transactions using Machine Learning (Model A), Rule-Based Behavioural Analysis (Model B), and a configurable Combined Risk Engine (Model C).

---

## Key Features

- **Modern Banking UI**: Navy blue, white, and light grey theme with sidebar navigation across 6 views:
  1. **Dashboard Overview**: KPI cards, Fraud Detection statistics, Donut & Bar charts (GDI+), recent transaction table, and Demo/ML.NET mode status banner.
  2. **Transaction Analysis (`TransactionForm`)**: Enter Transaction ID, Amount, Time, Details, and optional PCA vector (`V1–V28`) or load 1-click demonstration presets, then click **ANALYZE TRANSACTION**.
  3. **Fraud Detection (ML.NET)**: Import the Kaggle Credit Card Fraud Detection dataset (`creditcard.csv`), train and evaluate an ML.NET binary classifier (`SdcaLogisticRegression`), save/reload `TrainedModels/fraud_model.zip`, or run batch CSV scoring.
  4. **Transaction History**: Local JSON persistence (`Data/transaction_history.json`), search & filters, detail inspector, and human analyst review workflow (`Confirm Genuine`, `Confirm Fraud`, `Flag for Human Review`).
  5. **Reports & Export**: Summary statistics, Genuine vs. Fraudulent donut chart, Risk-Level distribution bar chart, and **Export to CSV**.
  6. **Settings**: Configure Model C weights (`0.70` / `0.30` default), risk thresholds (`< 0.30` LOW, `>= 0.70` HIGH), and Model B behavioural thresholds.

---

## Fraud Detection Architecture

1. **Model A — Machine Learning Prediction (`FraudPredictionService`)**
   - Supports Kaggle schema (`Time`, `V1`–`V28`, `Amount`, `Class`).
   - Uses `Class` (`0` = genuine, `1` = fraud) **strictly as the training label** and never as a prediction input.
   - Saves trained models to `TrainedModels/fraud_model.zip` alongside verified test-split metrics (`fraud_model.meta.json`).
   - When no trained model is available, operates in a **clearly labelled Demo Mode** instead of pretending a trained model exists.

2. **Model B — Behavioural Analysis (`BehaviourAnalyzer`)**
   - Evaluates invalid/non-positive amounts, unusual/elevated/micro-probing amounts, historical Z-score spikes, repeated amounts/IDs within a time window, velocity bursts, micro-then-large sequences, and off-hours timing.
   - Does **not** assume anonymized `V1`–`V28` columns represent customer identity, merchant details, or account history.

3. **Model C — Risk Assessment Engine (`RiskEngine`)**
   - Default formula: `Combined Risk Score = (0.70 × Model A Score) + (0.30 × Model B Score)`
   - Default thresholds: `LOW` (`< 0.30`), `MEDIUM` (`0.30` to `< 0.70`), `HIGH` (`>= 0.70`).
   - High-risk transactions are **flagged for human review** (`Flagged for Human Review — Do Not Auto-Block`).

---

## Project Structure

```text
FraudDetectionSystem/
├── Models/
│   ├── TransactionRecord.cs
│   ├── PredictionResult.cs
│   ├── RiskConfiguration.cs
│   └── ModelStatusInfo.cs
├── Services/
│   ├── FraudPredictionService.cs
│   ├── BehaviourAnalyzer.cs
│   ├── RiskEngine.cs
│   └── DataValidationService.cs
├── Data/
│   ├── AppPaths.cs
│   ├── CsvDataLoader.cs
│   ├── ReviewRepository.cs
│   ├── SettingsRepository.cs
│   └── SampleTransactionsProvider.cs
├── UI/
│   ├── ThemeColors.cs
│   ├── ChartControls.cs
│   ├── TransactionForm.cs
│   ├── DashboardForm.cs
│   └── DashboardForm.Pages.cs
├── Dataset/
│   └── README_KAGGLE.md
├── TrainedModels/
├── FraudDetectionSystem.csproj
└── Program.cs
```

---

## How to Build and Run

### Prerequisites
- Windows 11 (or Windows 10) with .NET 8 Desktop Runtime / .NET SDK (`net8.0-windows` compatible).

### Run from Terminal
```powershell
dotnet restore FraudDetectionSystem/FraudDetectionSystem.csproj
dotnet build FraudDetectionSystem/FraudDetectionSystem.csproj
dotnet run --project FraudDetectionSystem/FraudDetectionSystem.csproj
```

### Importing the Kaggle Dataset
1. Download `creditcard.csv` from Kaggle (`Credit Card Fraud Detection`).
2. Place it at `FraudDetectionSystem/Dataset/creditcard.csv` (or browse to it in the UI).
3. Open **Fraud Detection (ML.NET)** in the sidebar and click **Train & Save ML.NET Model**.
