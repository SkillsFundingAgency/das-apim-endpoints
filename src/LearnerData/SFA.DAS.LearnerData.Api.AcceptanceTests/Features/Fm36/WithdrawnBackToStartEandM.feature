Feature: WithdrawnBackToStart

A learner whose last day of learning is the same as their learning start date (withdrawn from the start) is still returned
in the FM36 block, with their on programme and English and Maths aims, but no price episode is generated.

Scenario: Learner withdrawn back to start still has the English and Maths aims
	Given the following price episodes
		| PriceEpisodeId | StartDate  | EndDate    |
		| 1              | 2024-08-01 | 2025-07-31 |
	And has the following sld onprogramme records
		| AimSequenceNumber | StartDate  | ExpectedEndDate | LearnAimRef  |
		| 1                 | 2024-08-01 | 2025-07-31      | TestLearnAim |
	And has the following sld englishAndMaths records
		| AimSequenceNumber | StartDate  | EndDate    | LearnAimRef | Amount |
		| 2                 | 2024-08-01 | 2025-07-31 | EmLrnA      | 1300   |
	And the learner withdraws on 2024-08-01
	When the FM36 block is retrieved for Academic Year 2425 Delivery Period 1
	Then there are 0 price episodes
	And there are 2 learning deliveries
	And the aim sequence numbers on the learning deliveries are
		| AimSequenceNumber | LearnAimRef  |
		| 1                 | TestLearnAim |
		| 2                 | EmLrnA       |
