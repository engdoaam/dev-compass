# Assignment
Implement RemainingForDocuments(contextWindow, instructions, question, history, reservedOutput). Reject context <= 0 and negative counts. Return signed remaining (negative is overflow).
Example: 10,000 - 1,000 - 500 - 3,000 - 2,000 = 3,500.
Challenge: include document count and safety margin, but never remove mandatory instructions.
