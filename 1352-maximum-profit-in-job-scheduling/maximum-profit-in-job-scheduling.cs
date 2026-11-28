public class Solution 
{
    public int JobScheduling(int[] startTime, int[] endTime, int[] profit)
    {
        int size = startTime.Length;

        int[] idx = [.. Enumerable.Range(0, size)];

        // Create two arrays, one for storing the maximum profit that can be obtained by choosing job i
        // The other for storing the maximum value till a specific index
        int[] jobProfitMax = new int[size], maxProfit = new int[size];

        Array.Sort(idx, (a, b) => endTime[a].CompareTo(endTime[b]));

        // Iterate all the jobs ascending by their end date
        for (int i = 0; i < size; ++i)
        {
            int curentJob = idx[i];

            // Check the index of the last job which can be started before starting current job
            int index = FindLastCompatibleJobIndex(i);

            // Now what we do is we add the current profit with the max profit value stored between [0..index]
            jobProfitMax[i] = profit[curentJob] + (index < 0 ? 0 : maxProfit[index]);

            // We also update the profit encountered till now, if thats the case
            maxProfit[i] = Math.Max(jobProfitMax[i], i - 1 >= 0 ? maxProfit[i - 1] : jobProfitMax[i]);
        }

        return maxProfit[size - 1];

        // Find the index of the last compatible job which ends before the start time of the current job
        int FindLastCompatibleJobIndex(int currentIndex)
        {
            return BinarySearch(0, currentIndex - 1);

            int BinarySearch(int li, int ls)
            {
                // Stop if we have no more elements to search
                if (li > ls)
                {
                    return -1;
                }

                // Get the middle index of the current search range
                int m = (li + ls) >> 1;

                // Check if the current job's start time is within the range of the middle job's end time
                if (endTime[idx[m]] <= startTime[idx[currentIndex]] && startTime[idx[currentIndex]] < endTime[idx[m + 1]])
                {
                    return m;
                }

                // If the current job's start time is less than the middle job's end time, search the left half; otherwise, search the right half
                return endTime[idx[m]] > startTime[idx[currentIndex]]
                    ? BinarySearch(li, m - 1)
                    : BinarySearch(m + 1, ls);
            }
        }
    }
}