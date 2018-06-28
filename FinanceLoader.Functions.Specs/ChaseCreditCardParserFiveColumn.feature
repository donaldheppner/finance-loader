Feature: ChaseCreditCardParserFiveColumn

Scenario: Parse a Chase Transaction
	Given I have a chase transaction
	And the description is "Hello"
	And the debit is 5.00
	When I parse the transaction
	Then I get a transaction whose values match

Scenario: Parse a Chase Transaction With Comma
	Given I have a chase transaction
	And the description is "Hello, world"
	And the debit is 5.00
	When I parse the transaction
	Then I get a transaction whose values match