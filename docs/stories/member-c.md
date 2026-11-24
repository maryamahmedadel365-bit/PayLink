# PayLink — Member C User Stories



## FR-16 — Service Fee Calculation



**Priority:** Must



**User Story:** As a customer, I want the service fee to be calculated automatically so that I know the total payment amount before confirming a transaction.



### Acceptance Criteria



**Scenario 1: Fixed fee**



- Given a customer paying an electricity or water bill,

- When the service fee is calculated,

- Then the fee must be 2.50 EGP.



**Scenario 2: Percentage fee**



- Given a customer making a mobile top-up,

- When the service fee is calculated,

- Then the fee must be 1.5% of the payment amount, with a minimum fee of 1 EGP.



**Scenario 3: Tiered fee**



- Given a customer paying an internet bill,

- When the service fee is calculated,

- Then the fee must be 2 EGP for amounts up to 200 EGP and 4 EGP for amounts above 200 EGP.



**Scenario 4: Promotional fee**



- Given an active promotion for the selected biller,

- When a payment fee is calculated during the promotion period,

- Then the service fee must be zero.



---



## FR-17 — Agent Payment and Commission



**Priority:** Should



**User Story:** As an agent, I want to pay bills on behalf of customers and receive commissions so that I am compensated for providing payment services.



### Acceptance Criteria



**Scenario 1: Successful agent payment**



- Given an agent making a payment on behalf of a customer,

- When the payment is completed successfully,

- Then 40% of the service fee must be credited to the agent's wallet.



**Scenario 2: Failed agent payment**



- Given an agent-assisted payment,

- When the payment fails,

- Then no commission must be credited to the agent.



**Scenario 3: Promotional payment**



- Given an agent-assisted payment with a promotional service fee of zero,

- When the payment completes,

- Then the commission must be zero.



---



## FR-18 — Payment Limits



**Priority:** Must



**User Story:** As a customer, I want payment limits to be enforced so that transactions comply with PayLink's financial and security rules.



### Acceptance Criteria



**Scenario 1: Minimum payment**



- Given a payment amount below 5 EGP,

- When the customer attempts to pay,

- Then the payment must be rejected with a clear reason.



**Scenario 2: Maximum payment**



- Given a payment amount above 10,000 EGP,

- When the customer attempts to pay,

- Then the payment must be rejected with a clear reason.



**Scenario 3: Basic account daily limit**



- Given a customer with a basic account,

- When a new payment would exceed the daily limit of 5,000 EGP,

- Then the payment must be rejected with a clear reason.



**Scenario 4: Verified account daily limit**



- Given a customer with a verified account,

- When a new payment would exceed the daily limit of 30,000 EGP,

- Then the payment must be rejected with a clear reason.



---



## FR-19 — Payment Velocity Restrictions



**Priority:** Should



**User Story:** As a fraud prevention officer, I want excessive payment activity to be restricted so that suspicious transactions can be prevented.



### Acceptance Criteria



**Scenario 1: Excessive payment activity**



- Given an account that has made five payments within 60 seconds,

- When a sixth payment is attempted within that period,

- Then the account must be blocked for 10 minutes.



**Scenario 2: Blocked account**



- Given an account temporarily blocked by the velocity rule,

- When another payment is attempted during the blocking period,

- Then the payment must be rejected.



**Scenario 3: Blocking period expiration**



- Given an account temporarily blocked by the velocity rule,

- When the 10-minute blocking period expires,

- Then the temporary velocity restriction must be removed.



---



## FR-22 — Customer Notifications



**Priority:** Must



**User Story:** As a customer, I want to receive notifications about my payment status so that I know whether my transaction has succeeded or failed.



### Acceptance Criteria



**Scenario 1: Successful payment**



- Given a payment that has been completed successfully,

- When the payment status becomes Completed,

- Then an SMS and a push notification must be sent to the customer.



**Scenario 2: Failed payment**



- Given a payment that has failed,

- When the failure is confirmed,

- Then an SMS and a push notification must be sent to the customer with a clear failure reason.



---



## FR-23 — Notification Retries



**Priority:** Should



**User Story:** As a customer, I want failed notifications to be retried so that temporary notification service failures do not prevent me from receiving payment updates.



### Acceptance Criteria



**Scenario 1: Notification delivery failure**



- Given an SMS or email that fails to be delivered,

- When the notification service detects the failure,

- Then the notification must be retried up to three times.



**Scenario 2: Unsuccessful retries**



- Given a notification that has failed all three retry attempts,

- When the final retry fails,

- Then the notification must be marked as undelivered.



**Scenario 3: Notification provider outage**



- Given a successfully completed payment and an unavailable SMS provider,

- When notification delivery fails,

- Then the payment must remain Completed while notification retries are performed.



---



## FR-24 — Configurable Fees and Limits



**Priority:** Should



**User Story:** As an administrator, I want to modify service fees and payment limits without redeploying the application so that business rules can be updated efficiently.



### Acceptance Criteria



**Scenario 1: Update service fees**



- Given an authorized administrator,

- When a valid service fee configuration is updated,

- Then subsequent applicable payments must use the updated fee without application redeployment.



**Scenario 2: Update payment limits**



- Given an authorized administrator,

- When a valid payment limit is updated,

- Then subsequent payment requests must be evaluated using the updated limit without application redeployment.


