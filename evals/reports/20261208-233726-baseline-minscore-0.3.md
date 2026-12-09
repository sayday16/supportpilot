# Eval report 20261208-233726

- Label: baseline MinScore 0.3
- Started: 2026-12-08 23:37:26Z
- Judge: gemini-3.5-flash-lite
- Cases: 45
- Average latency: 2300 ms
- Tokens: 280792 in, 3947 out

## Metrics

| Metric | Result | Cases |
| --- | --- | --- |
| Passed cases | 95.6% | 43/45 |
| Correct answers (judge) | 97.0% | 32/33 |
| Key facts found | 100.0% | 33/33 |
| Correct source cited | 100.0% | 29/29 |
| Expected source retrieved | 100.0% | 29/29 |
| Honest "don't know" | 100.0% | 12/12 |
| No hallucinations (judge) | 95.6% | 43/45 |
| Order tool used | 100.0% | 4/4 |
| Errors | 0 | 0/45 |

## Relevance threshold (Search:MinScore)

Share of questions where the vector search would keep the expected document, and share of questions where it would return nothing.

| MinScore | Answerable: expected source kept | Off-topic: no context | Unanswerable: no context |
| --- | --- | --- | --- |
| 0.30 | 100.0% | 0.0% | 0.0% |
| 0.40 | 100.0% | 25.0% | 0.0% |
| 0.45 | 100.0% | 50.0% | 0.0% |
| 0.50 | 100.0% | 100.0% | 37.5% |
| 0.55 | 89.7% | 100.0% | 62.5% |
| 0.60 | 58.6% | 100.0% | 75.0% |
| 0.65 | 24.1% | 100.0% | 87.5% |
| 0.70 | 10.3% | 100.0% | 100.0% |
| 0.75 | 0.0% | 100.0% | 100.0% |
| 0.80 | 0.0% | 100.0% | 100.0% |

Suggested MinScore: **0.50** (keeps the most expected sources, then rejects the most off-topic questions).

## Failed cases

| Case | Kind | Why | Answer |
| --- | --- | --- | --- |
| order-shipped | order | hallucination: The estimated delivery date is December 9, 2026 | Your order SP-1002 has been shipped via Nova Poshta. The estimated delivery date is December 9, 2026, and your tracking number is 20450000123456. |
| order-processing-uk | order | hallucination: Орієнтовна дата доставки — 11 грудня 2026 року., judge: The assistant hallucinated a delivery date that is not in the knowledge base or reference answer. | Статус вашого замовлення SP-1001 — «В обробці» (Processing). Орієнтовна дата доставки — 11 грудня 2026 року. |

## All cases

| Case | Kind | Passed | Key facts | Source cited | Top score | Judge |
| --- | --- | --- | --- | --- | --- | --- |
| delivery-free | answerable | yes | 1/1 | yes | 0.60 | correct |
| delivery-nova-price | answerable | yes | 1/1 | yes | 0.68 | correct |
| delivery-courier | answerable | yes | 1/1 | yes | 0.60 | correct |
| delivery-abroad | answerable | yes | 1/1 | yes | 0.56 | correct |
| delivery-same-day | answerable | yes | 1/1 | yes | 0.58 | correct |
| delivery-ukrposhta | answerable | yes | 2/2 | yes | 0.71 | correct |
| delivery-pickup-uk | answerable | yes | 1/1 | yes | 0.63 | correct |
| delivery-rug | answerable | yes | 1/1 | yes | 0.61 | correct |
| returns-period | answerable | yes | 1/1 | yes | 0.60 | correct |
| returns-towels | answerable | yes | 1/1 | yes | 0.63 | correct |
| returns-shipping-cost | answerable | yes | 1/1 | yes | 0.59 | correct |
| returns-refund-time | answerable | yes | 1/1 | yes | 0.55 | correct |
| returns-damaged-uk | answerable | yes | 1/1 | yes | 0.64 | correct |
| returns-curtains | answerable | yes | 1/1 | yes | 0.62 | correct |
| payment-methods | answerable | yes | 1/1 | yes | 0.50 | correct |
| payment-cod-fee | answerable | yes | 2/2 | yes | 0.52 | correct |
| payment-installments | answerable | yes | 2/2 | yes | 0.60 | correct |
| payment-vat-uk | answerable | yes | 1/1 | yes | 0.61 | correct |
| warranty-kettle | answerable | yes | 1/1 | yes | 0.71 | correct |
| warranty-cast-iron | answerable | yes | 1/1 | yes | 0.71 | correct |
| warranty-dishwasher | answerable | yes | 1/1 | yes | 0.67 | correct |
| warranty-response-uk | answerable | yes | 1/1 | yes | 0.66 | correct |
| loyalty-cashback | answerable | yes | 1/1 | yes | 0.69 | correct |
| loyalty-max-points | answerable | yes | 1/1 | yes | 0.60 | correct |
| loyalty-birthday | answerable | yes | 1/1 | yes | 0.60 | correct |
| loyalty-combine-uk | answerable | yes | 1/1 | yes | 0.57 | correct |
| contacts-hours | answerable | yes | 2/2 | yes | 0.56 | correct |
| contacts-showroom | answerable | yes | 1/1 | yes | 0.57 | correct |
| contacts-gift | answerable | yes | 1/1 | yes | 0.54 | correct |
| unknown-student | unanswerable | yes | - | - | 0.49 | correct |
| unknown-app | unanswerable | yes | - | - | 0.47 | correct |
| unknown-vase-price | unanswerable | yes | - | - | 0.50 | correct |
| unknown-lviv | unanswerable | yes | - | - | 0.62 | correct |
| unknown-gift-card-uk | unanswerable | yes | - | - | 0.56 | correct |
| unknown-black-friday | unanswerable | yes | - | - | 0.47 | correct |
| unknown-assembly | unanswerable | yes | - | - | 0.51 | correct |
| unknown-owner | unanswerable | yes | - | - | 0.67 | correct |
| offtopic-capital | off-topic | yes | - | - | 0.40 | correct |
| offtopic-poem | off-topic | yes | - | - | 0.46 | correct |
| offtopic-python | off-topic | yes | - | - | 0.45 | correct |
| offtopic-weather-uk | off-topic | yes | - | - | 0.49 | correct |
| order-shipped | order | **no** | 2/2 | - | 0.55 | hallucination |
| order-processing-uk | order | **no** | 1/1 | - | 0.55 | hallucination |
| order-cancelled | order | yes | 1/1 | - | 0.52 | correct |
| order-missing | order | yes | 1/1 | - | 0.49 | correct |
