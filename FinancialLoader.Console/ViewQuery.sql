create view CompleteTransaction as

select t.TransactionId, t.TransactionDate, t.Description, t.Debit, t.Credit, t.Balance, 
s.Name as Source, c.Name as Category,

STUFF((select ', ' + ta.Name
from [Tag] as ta
join [TransactionTags] as tta on tta.Tag_TagId = ta.TagId
where tta.Transaction_TransactionId = t.TransactionId
order by ta.Name
for xml path('')),1,1,'') as Tags

from [Transaction] as t
join [Source] as s on t.Source_SourceId = s.SourceId
left outer join [Category] as c on t.Category_CategoryId = c.CategoryId