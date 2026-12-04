# AGRICULTURAL HARVEST COLLECTION & PROCESSING

# MANAGEMENT SYSTEM

### Software Implementation Document

### Version 1.0 | November 2026

**System scope** Management of harvesting, cleaning, sorting, rejection, and group-level production reporting across six agricultural groups.

**Performance basis** Group-based performance only. The system does not calculate individual member productivity.

**Measurement unit** Kilograms (KG)

Prepared as an initial implementation proposal. Business rules and operational assumptions should be validated with the agricultural management team before development.

Agricultural Harvest Collection & Processing Management System Page 1

-- page 1 --

## Document Contents

- 1. Introduction
- 2. Business Process Overview
- 3. System Functional Requirements
- 4. User Roles and Responsibilities
- 5. Database Design Overview
- 6. Business Rules and Calculations
- 7. Non-Functional Requirements
- 8. Proposed System Screens
- 9. Implementation Phases
- 10. Acceptance Criteria
- 11. Assumptions and Future Enhancements
- 12. Expected Project Outcome
#### Key operating principle

The system records the total harvest and processing output of each group. A harvest registrar records the group’s total harvested quantity, and a processing registrar records the clean and rejected quantities. Member-level productivity is outside the scope of this system.

## 1. Introduction

#### 1.1 Purpose

The purpose of this system is to digitize and manage agricultural herb harvesting, collection, cleaning, sorting, and production monitoring across six agricultural groups. The system will record daily harvested quantities, monitor the cleaning process, track rejected herbs, and generate daily, monthly, and annual production reports.

#### 1.2 Project Objectives

- Digitize daily agricultural harvest registration.
- Monitor production across six groups.
- Record cleaned and rejected herb quantities.
- Improve production accountability and data accuracy.
- Generate automated production reports.
- Compare group-level productivity.
- Maintain historical transaction records.
#### 1.3 Project Scope

The system will cover six agricultural groups, each consisting of multiple members. It will measure performance at the group level and will not calculate or evaluate individual member productivity.

## 2. Business Process Overview

The system follows the workflow below:

-- page 2 --

|Stage|Process|
|---|---|
|1. Group management|Register the six groups and maintain their member lists.|
|2. Harvest collection|An authorized harvest registrar selects a group and records its total harvested quantity in KG.|
|3. Cleaning and sorting|A processing registrar selects the harvest record and enters the clean and dirty/rejected quantities.|
|4. Rejection and disposal|Dirty herbs are recorded as rejected and marked as discarded. They are not reprocessed or added to usable inventory.|
|5. Reporting and monitoring|The system generates group-wise daily, monthly, and annual production reports.|

#### Example transaction

|Description|Quantity|Outcome|
|---|---|---|
|Total harvested|50 KG|Received for processing|
|Clean herbs|30 KG|Accepted / usable|
|Dirty herbs|20 KG|Rejected / discarded|
|Unaccounted difference|0 KG|All processed quantity reconciled|

**Control:** Clean quantity plus rejected quantity must equal the quantity processed, unless a separately authorized and documented processing-loss rule is introduced.

## 3. System Functional Requirements

#### 3.1 Group Management

- Allow administrators to register agricultural groups.
- Support six groups initially, with the ability to add more if authorized.
- Register members under their respective groups.
- Update group information and view group membership.
- Activate or deactivate groups.
#### 3.2 Harvest Collection Management

- Allow authorized users to register daily harvest transactions.
- Select the agricultural group and enter the harvest date.
- Record the group's total harvested quantity in KG.
- Generate a unique harvest transaction reference.
- Record the user who registered the transaction.
- Allow authorized users to view harvest history.
- Prevent invalid quantities and apply configured duplicate-entry controls.
#### 3.3 Cleaning and Sorting Management

- Display recorded harvest transactions awaiting processing.
- Allow an authorized processing user to select a harvest transaction.

-- page 3 --

- Record clean quantity and dirty/rejected quantity in KG.
- Automatically calculate cleaning efficiency and rejection rate.
- Record processing date and responsible user.
- Validate processing quantities against the quantity available for processing.
#### 3.4 Rejected Herb Management

- Record rejected quantities and, where required, rejection reasons.
- Maintain rejection and disposal history.
- Mark rejected herbs as discarded.
- Exclude discarded quantities from usable production totals.
- Prevent rejected quantities from being added to usable inventory.
#### 3.5 Production Monitoring

- Display total daily harvested quantities.
- Display total cleaned and rejected quantities.
- Monitor production across all six groups.
- Compare group production over selected periods.
- Calculate cleaning efficiency and rejection percentages.
#### 3.6 Reporting and Analytics

- Generate daily harvest reports.
- Generate daily cleaning and sorting reports.
- Generate monthly production reports.
- Generate group-wise production and performance comparisons.
- Generate rejection reports.
- Generate annual production summaries.
- Allow filtering by group and date range; export options may be confirmed during design.
#### 3.7 User and Role Management

- Register and manage system users.
- Assign user roles and permissions.
- Control access to functions according to role.
- Separate harvest registration and processing responsibilities where required.
- Track the user responsible for each transaction.
#### 3.8 Audit Trail

- Record transaction creation dates and responsible users.
- Track modifications to important records.
- Maintain historical transaction records.
- Support accountability and review of system activities.

-- page 4 --

## 4. User Roles and Responsibilities

|User role|Responsibilities|
|---|---|
|System Administrator|Manage users, groups, system settings, and permissions.|
|Harvest Registrar|Register daily harvested quantities for a group.|
|Processing Registrar|Record cleaning and sorting results for a harvest record.|
|Supervisor|Review harvest and processing records and follow up on exceptions.|
|Management|View dashboards, production summaries, and group performance reports.|

Harvest Registrar and Processing Registrar may be different users. Each transaction must identify the person who recorded it. Access permissions should be configurable by the administrator.

## 5. Database Design Overview

The following entities are proposed for the initial database design. The final schema, data types, indexes, constraints, and relationships should be confirmed during technical design.

|Table|Purpose|
|---|---|
|Groups|Stores agricultural group information.|
|Members|Stores member details and the group to which each member belongs.|
|Users|Stores system user accounts and authentication information.|
|Roles|Stores available system roles.|
|UserRoles|Maps users to their assigned roles.|
|HarvestRecords|Stores daily group harvest transactions.|
|ProcessingRecords|Stores clean and rejected quantities linked to harvest records.|
|RejectionRecords (optional)|Stores additional rejection and disposal details if separate tracking is required.|
|AuditLogs|Stores user activity and important transaction changes.|

-- page 5 --

#### 5.1 Key Data Fields

|Entity|Suggested fields|
|---|---|
|Groups|GroupID, GroupName, Description, IsActive|
|Members|MemberID, GroupID, FullName, IsActive|
|Users|UserID, Username, PasswordHash, IsActive|
|HarvestRecords|HarvestID, GroupID, RecordedBy, HarvestDate, TotalKG|
|ProcessingRecords|ProcessingID, HarvestID, RecordedBy, ProcessingDate, CleanKG, RejectedKG|
|RejectionRecords|RejectionID, ProcessingID, RejectedKG, Reason, DisposalDate|
|Roles / UserRoles|RoleID, RoleName; UserID, RoleID|
|AuditLogs|LogID, UserID, Action, CreatedAt|

Design note: RejectionRecords may be implemented as a separate table or as fields within ProcessingRecords. A separate table is useful when the organization needs detailed disposal records, reasons, approvals, or multiple disposal events.

## 6. Business Rules and Calculations

|Rule|Description|
|---|---|
|BR-01|Every harvest record must belong to one agricultural group.|
|BR-02|Harvest quantities must be greater than zero.|
|BR-03|Each harvest transaction must identify its registrar.|
|BR-04|Processing must reference an existing harvest record.|
|BR-05|Clean and rejected quantities must be recorded separately.|
|BR-06|Clean quantity plus rejected quantity must equal the quantity processed, unless a documented processing-loss rule is approved.|
|BR-07|Rejected herbs are permanently discarded.|
|BR-08|Rejected quantities must not be counted as usable production or inventory.|
|BR-09|Performance calculations are group-based, not individual-based.|
|BR-10|Transactions must retain date and user information.|

#### 6.1 Calculation Formulas

**Total Harvested Quantity (H)** = Sum of daily harvested KG for the selected group and period. **Total Clean Quantity (C)** = Sum of accepted clean KG for the selected group and period. **Total Rejected Quantity (R)** = Sum of rejected KG for the selected group and period. **Cleaning Efficiency** = (C ÷ processed quantity) × 100. **Rejection Rate** = (R ÷ processed quantity) × 100. For a fully processed harvest with no separately recorded loss, processed quantity equals harvested quantity. If processing may occur in multiple batches, efficiency and rejection rates should be calculated from the quantities actually processed in the selected period.

-- page 6 --

|Example metric|Value|
|---|---|
|Harvested / processed|50 KG|
|Cleaned / accepted|30 KG|
|Rejected / discarded|20 KG|
|Cleaning efficiency|60%|
|Rejection rate|40%|

## 7. Non-Functional Requirements

|Requirement|Description|
|---|---|
|Security|Users must authenticate before accessing the system.|
|Authorization|Access must be controlled according to user roles and permissions.|
|Performance|Dashboards and reports should load efficiently under expected usage.|
|Reliability|Transactions must be saved accurately and protected against accidental loss.|
|Data integrity|Harvest and processing quantities must be validated.|
|Usability|Interfaces should be simple and usable by staff with basic computer skills.|
|Backup|Database backups should be performed regularly and recovery should be testable.|
|Auditability|Important user activities and transaction changes must be recorded.|
|Scalability|The system should support additional groups if the organization expands.|

## 8. Proposed System Screens

- Login Page
- Dashboard
- Group List
- Group Details and Members
- Harvest Registration
- Harvest History
- Pending Processing Records
- Cleaning and Sorting Registration
- Processing History
- Rejection and Disposal History
- Production Reports
- Group Performance Comparison
- User Management
- Role and Permission Management
- Audit Logs

-- page 7 --

## 9. Implementation Phases

|Phase|Activities|
|---|---|
|Phase 1 – Requirement Analysis|Understand current workflows; confirm business rules; identify users and responsibilities; validate functional requirements.|
|Phase 2 – UI/UX and Database Design|Design application screens; prepare database structure; define workflows; review designs with stakeholders.|
|Phase 3 – Backend Development|Implement authentication, authorization, group management, harvest registration, processing, calculations, and validations.|
|Phase 4 – Frontend Development|Develop dashboard, registration interfaces, group and processing screens, and integrate with backend APIs.|
|Phase 5 – Reporting and Testing|Implement reports; test calculations and validation; perform functional and integration testing; conduct UAT.|
|Phase 6 – Deployment and Training|Deploy the application; configure accounts; train users; provide operational documentation.|

## 10. Acceptance Criteria

- All six agricultural groups can be registered and managed.
- Group members can be registered without individual productivity calculations.
- Authorized users can record daily group harvest quantities.
- Different users can register harvest and processing transactions.
- Processing results correctly distinguish clean and rejected quantities.
- Rejected herbs are marked as discarded and excluded from usable production totals.
- The system correctly calculates cleaning efficiency and rejection rates.
- Daily and monthly reports are generated accurately.
- Management can compare production among all six groups.
- Unauthorized users cannot access restricted functions.
- Transaction history and user accountability are maintained.
## 11. Assumptions and Future Enhancements

#### 11.1 Initial Implementation Assumptions

- The system initially supports six agricultural groups.
- Each group consists of multiple members.
- Harvest registration is performed at group level.
- One authorized user records the group's total harvest.
- Another authorized user records cleaning and sorting results.
- All quantities are measured in kilograms (KG).
- Dirty herbs are rejected and discarded.
- Individual member productivity is not measured.
- Monthly reports are based on group production totals.

-- page 8 --

#### 11.2 Potential Future Enhancements

- Warehouse and inventory management for accepted herbs.
- Product delivery and distribution tracking.
- Sales and financial management.
- Mobile application for field data collection.
- Offline data collection with synchronization.
- Advanced production analytics and forecasting. Inventory and delivery functionality are not included in the initial scope until the organization confirms where accepted herbs are stored or delivered after processing.
## 12. Expected Project Outcome

After implementation, the organization will have a centralized system to manage its agricultural harvesting and processing activities. Management will be able to identify how much each group harvested, how much was cleaned, how much was rejected and discarded, which group had the highest production, the overall cleaning efficiency, and which users registered each transaction. The system is expected to improve production record accuracy, operational accountability, reporting efficiency, and management decision-making.

#### 12.1 Outstanding Business Decision

Before final technical design, management should confirm where accepted herbs are stored or delivered after processing. This decision will determine whether a warehouse, inventory, or delivery module is required in a later phase.

**Document Status:** Initial implementation proposal – subject to stakeholder review and approval.

-- page 9 --
