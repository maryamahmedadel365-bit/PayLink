```mermaid
flowchart LR

%% Primary actors
A1["👤 Customer"]
A2["👤 Agent"]
A3["👤 Admin"]
A4["👤 Support Employee"]
A5["⏰ Scheduler"]

%% PayLink system boundary
subgraph PayLink["PayLink System"]
    direction LR

    subgraph Accounts["Accounts and Wallet"]
        direction TB
        UC01(["UC01: Register Account"])
        UC02(["UC02: Upgrade Customer to Verified"])
        UC03(["UC03: View Wallet and Transaction History"])
        UC04(["UC04: Top Up Wallet (card or agent cash)"])
        UC05(["UC05: Block / Unblock Account"])
    end

    subgraph Catalog["Catalog and Admin"]
        direction TB
        UC06(["UC06: Manage Billers and Services"])
        UC07(["UC07: Browse Biller Catalog"])
        UC08(["UC08: Manage Fees, Promotions and Limits"])
        UC09(["UC09: View Daily Business Totals"])
    end

    subgraph Payments["Payment Processing"]
        direction TB
        UC10(["UC10: Run Bill Inquiry"])
        UC11(["UC11: Pay Bill (customer, or agent on behalf of a customer)"])
        UC12(["UC12: Calculate Service Fee (internal)"])
        UC13(["UC13: Perform Fraud Checks (internal)"])
        UC14(["UC14: Check Idempotency (internal)"])
        UC15(["UC15: Enforce Payment Life Cycle (internal)"])
        UC16(["UC16: Hold Funds (internal)"])
        UC17(["UC17: Submit Payment to Biller (internal)"])
        UC18(["UC18: Record Ledger Entry (internal)"])
        UC19(["UC19: Write Audit Log (internal)"])
        UC21(["UC21: Auto-Block Account (Velocity Rule)"])
        UC22(["UC22: Release Hold and Refund Failed Payment"])
        UC23(["UC23: Credit Agent Commission"])
        UC24(["UC24: Re-query Unknown Payment"])
        UC25(["UC25: Process Asynchronous Biller Callback"])
        UC27(["UC27: Search Payment and View History"])
        UC28(["UC28: Request Refund of Completed Payment"])
        UC29(["UC29: Review Refund Request (approve or reject)"])
        UC34(["UC34: Submit NetCo Daily Batch (optional)"])
    end

    subgraph Notifications["Notifications"]
        direction TB
        UC20(["UC20: Send Notification"])
        UC26(["UC26: Retry Failed Notification"])
    end

    subgraph Reconciliation["Reconciliation"]
        direction TB
        UC30(["UC30: Run Nightly Reconciliation"])
        UC31(["UC31: Flag Reconciliation Differences"])
        UC32(["UC32: Fail Unreceived Unknown Payment"])
        UC33(["UC33: View Reconciliation Report"])
    end
end

%% External system actors
E1["🏢 External Biller Systems (ElectroCo, AquaCo, TopUpNet, NetCo)"]
E2["🏢 SMS Provider"]

%% Actor associations
A1 --- UC01
A1 --- UC03
A1 --- UC04
A1 --- UC07
A1 --- UC10
A1 --- UC11
A1 --- UC28

A2 --- UC04
A2 --- UC07
A2 --- UC10
A2 --- UC11

A3 --- UC02
A3 --- UC06
A3 --- UC08
A3 --- UC09

A4 --- UC05
A4 --- UC27
A4 --- UC29
A4 --- UC33

A5 --- UC24
A5 --- UC26
A5 --- UC30
A5 --- UC34

E1 --- UC10
E1 --- UC17
E1 --- UC24
E1 --- UC25
E1 --- UC30
E1 --- UC34

E2 --- UC20
E2 --- UC26

%% Include relationships (base -> included)
UC11 -.->|"«include»"| UC10
UC11 -.->|"«include»"| UC14
UC11 -.->|"«include»"| UC13
UC11 -.->|"«include»"| UC16
UC11 -.->|"«include»"| UC17
UC11 -.->|"«include»"| UC15
UC11 -.->|"«include»"| UC20
UC10 -.->|"«include»"| UC12
UC16 -.->|"«include»"| UC18
UC04 -.->|"«include»"| UC18
UC22 -.->|"«include»"| UC18
UC18 -.->|"«include»"| UC19
UC02 -.->|"«include»"| UC19
UC05 -.->|"«include»"| UC19
UC06 -.->|"«include»"| UC19
UC08 -.->|"«include»"| UC19
UC30 -.->|"«include»"| UC31
UC32 -.->|"«include»"| UC22
UC29 -.->|"«include»"| UC20

%% Extend relationships (extending -> base)
UC21 -.->|"«extend» [more than 5 payments in 60 s]"| UC13
UC22 -.->|"«extend» [biller refuses, payment Failed]"| UC11
UC24 -.->|"«extend» [biller timeout over 10 s, payment Unknown]"| UC11
UC25 -.->|"«extend» [TopUpNet replied accepted]"| UC11
UC23 -.->|"«extend» [agent payment Completed and fee above 0]"| UC11
UC26 -.->|"«extend» [SMS provider fails]"| UC20
UC32 -.->|"«extend» [Unknown payment missing from settlement file]"| UC30
UC34 -.->|"«extend» [biller is NetCo]"| UC17

%% Styling
classDef primary fill:#DCEBFF,stroke:#245A9B,color:#17365D,stroke-width:1.5px;
classDef external fill:#FCE8D5,stroke:#B45F06,color:#783F04,stroke-width:1.5px;
class A1,A2,A3,A4,A5 primary;
class E1,E2 external;

classDef usecase fill:#FFFFFF,stroke:#444444,color:#222222,stroke-width:1.2px;
class UC01,UC02,UC03,UC04,UC05,UC06,UC07,UC08,UC09,UC10,UC11,UC12,UC13,UC14,UC15,UC16,UC17,UC18,UC19,UC20,UC21,UC22,UC23,UC24,UC25,UC26,UC27,UC28,UC29,UC30,UC31,UC32,UC33,UC34 usecase;
%% Actor association colors - High Contrast

%% Customer - Strong Blue
linkStyle 0,1,2,3,4,5,6 stroke:#0057D9,stroke-width:3px;

%% Agent - Dark Green
linkStyle 7,8,9,10 stroke:#00802B,stroke-width:3px;

%% Admin - Deep Purple
linkStyle 11,12,13,14 stroke:#8000CC,stroke-width:3px;

%% Support Employee - Dark Orange
linkStyle 15,16,17,18 stroke:#D35400,stroke-width:3px;

%% Scheduler - Strong Red
linkStyle 19,20,21,22 stroke:#CC0000,stroke-width:3px;

%% External Biller Systems - Dark Teal
linkStyle 23,24,25,26,27,28 stroke:#007C91,stroke-width:3px;

%% SMS Provider - Deep Pink
linkStyle 29,30 stroke:#C2185B,stroke-width:3px;
```