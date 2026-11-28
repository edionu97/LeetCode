public class Solution 
{
    public int JobScheduling(int[] startTime, int[] endTime, int[] profit)
    {
        int size = startTime.Length;

        // Create a list of jobs from the input arrays
        Job[] jobs = new Job[size];
        for (int i = 0; i < size; ++i)
        {
            jobs[i] = new Job(startTime[i], endTime[i], profit[i]);
        }

        // Create two arrays, one for storing the maximum profit that can be obtained by choosing job i
        // The other for storing the maximum value till a specific index
        int[] jobProfitMax = new int[size];
        int[] maxProfit = new int[size];

        Array.Sort(jobs, (a, b) => a.End.CompareTo(b.End));

        // Iterate all the jobs ascending by their end date
        for (int i = 0; i < size; ++i)
        {
            Job curentJob = jobs[i];

            // Check the index of the last job which can be started before starting current job
            int index = FindLastCompatibleJobIndex(i);

            // Now what we do is we add the current profit with the max profit value stored between [0..index]
            jobProfitMax[i] = curentJob.Profit + (index < 0 ? 0 : maxProfit[index]);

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
                if (jobs[m].End <= jobs[currentIndex].Start && jobs[currentIndex].Start < jobs[m + 1].End)
                {
                    return m;
                }

                // If the middle job's end time is greater than the current job's start time, search the left half; otherwise, search the right half
                return jobs[m].End > jobs[currentIndex].Start ? BinarySearch(li, m - 1) : BinarySearch(m + 1, ls);
            }
        }
    }

    public record struct Job(int Start, int End, int Profit);
}