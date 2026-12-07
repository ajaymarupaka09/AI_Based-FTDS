# Kaggle Credit Card Fraud Detection Dataset Instructions

Place the Kaggle **`creditcard.csv`** dataset file in this folder (`FraudDetectionSystem/Dataset/creditcard.csv`), or select it from anywhere on disk inside the application's **Fraud Detection (ML.NET)** page.

## Expected Schema
The loader supports the official Kaggle Credit Card Fraud Detection CSV columns:
- `Time` (seconds elapsed between each transaction and the first transaction)
- `V1` through `V28` (anonymized PCA principal components)
- `Amount` (transaction amount)
- `Class` (`0` = genuine, `1` = fraudulent — used **strictly as the training label**, never as a prediction input)

## How to Import & Train in the App
1. Download `creditcard.csv` from Kaggle (`mlg-ulb/creditcardfraud`).
2. Copy `creditcard.csv` into `FraudDetectionSystem/Dataset/creditcard.csv`.
3. Launch the application and open **Fraud Detection (ML.NET)** from the left sidebar.
4. Click **Train & Save ML.NET Model**.
5. Once trained, the model is saved to `FraudDetectionSystem/TrainedModels/fraud_model.zip` and automatically reused on future launches.

> Without `creditcard.csv`, the application runs cleanly in **Demo Mode**, clearly labelling all Model A predictions as heuristic demo estimates.
